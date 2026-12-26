// QaPlaytest.cs - play a built Unity game like a player: real Input System input (virtual keyboard, mouse, gamepad),
// screenshots, telemetry, and checks computed from the running scene (colliders, routes, HUD text).
//
// Install: copy this QA folder (QaPlaytest.cs, QA.Playtest.asmdef, link.xml) to <project>/Assets/QA. It compiles only
// when the project has the Input System package and is inert unless the player starts with -qaSteps / -qaStepsFile.
// Driven by unity-playtest.py; by hand:
//   <Game.exe | Game.app/Contents/MacOS/Game> -screen-fullscreen 0 -logFile out/player.log -qaOut out -qaTrack "Player,AI*" -qaSteps "wait 3; shot title; key Enter; ..."
// In a running Editor's Play mode (e.g. `unity command eval`): QA.QaPlaytest.Run("wait 1; shot a", "<out dir>", "Player");
//
// Steps (separated by ';' or new lines, '#' starts a comment; a value with spaces or ';' in "..." or '...'):
//   wait S | waitlog TEXT [S] (until the game logs TEXT; lines since the previous step began count) | waitscene NAME [S] | timescale V | scene NAME (setup) | log TEXT
//   rmbcheck                          isolated, uncapped frame sample before and during a primary skill
//   shot NAME | shots N INTERVAL NAME | record SEC FPS NAME   (record: frames rec_NN_NAME_FFFF.png; unity-playtest.py encodes rec_NN_NAME.mp4)
//   film SEC FPS NAME | endfilm    start a fixed-step recording in parallel with inputs, then wait for the last frame
//   fightwatch [FPS]               sample the next combat room at hit/clear, optionally pace input by simulation frames
//   key K [K...] | down K | up K | hold K S          keys: Input System Key names (W, Space, Enter, Escape, LeftShift,
//                                                     UpArrow, Digit1, F1 ...); aliases up down left right shift ctrl alt esc
//        hold (and a timed stick / trigger / padhold) also prints a MOVE line: how the first tracked object moved in its
//        own frame and which way its heading turned
//   click X Y | click @TEXT | rclick X Y | mouse X Y | mdown | mup | look DX DY [S] | scroll DY
//        X Y < 1 are fractions of the screen from the top-left, else pixels from the top-left; @TEXT = a UI element whose
//        name or text contains TEXT (uGUI or UI Toolkit)
//   stick left|right X Y [S] | trigger left|right V [S] | pad BUTTON | padhold BUTTON S   (virtual gamepad: South, East,
//        North, West, Start, Select, LeftShoulder, RightShoulder, DpadUp ...)
//   tel                                  print one telemetry line per tracked object now
//   audit colliders [MAXDIST]            SEE-NOT-HIT (drawn but passable), HIDDEN-BLOCKER, NEGATIVE-SCALE
//   audit near X,Y,Z [R]                 every collider (with physics material and rigidbody) and collider-less renderer there
//   audit route NAME|pts:x,y,z|...|tel [WIDTH] [HEIGHT] [loop]   solid objects inside a corridor along a path: a GameObject's
//        LineRenderer or ordered children, explicit points, or the path the first tracked object actually travelled
//   audit hud [WxH,WxH...]               OVERLAP / OFFSCREEN / OVERFLOW / TINY / NOFONT text on screen-space uGUI and UI Toolkit, plus
//        every visible text and where it is (optionally at other window sizes)
//   quit
// Output: <out>/qa.log (step log, audits, errors the game logged), <out>/tel.log (TEL lines), <out>/shot_NN_NAME.png.
// Telemetry: TEL t=<s> who=<name> x= y= z= v=<m/s> yaw=<deg> [in=1] [+ the string returned by a public string QaTel() method on
// any component of that object, e.g. "hp=80 score=1200 stage=2"]. The game's own Debug.Log lines starting "TEL " are
// copied into tel.log too.
// Input reaches code that reads the Input System (InputActions, PlayerInput, Keyboard.current ...). Code that reads the
// legacy UnityEngine.Input class does not see these devices.
#if QA_HAS_INPUTSYSTEM
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;
using Object = UnityEngine.Object;

namespace QA
{
    [Preserve]
    public class QaPlaytest : MonoBehaviour
    {
        static readonly CultureInfo IC = CultureInfo.InvariantCulture;
        static QaPlaytest active;

        string steps, outDir, trackSpec;
        float telEvery = 0.25f, timeoutSec, nextTel, nextResolve, lastFrameT;
        bool quitAtEnd;
        StreamWriter qaLog, telLog;
        int shotN, errorsSeen, framesTotal, stepNo;
        float worstFrame, sumFrame;
        readonly List<Transform> tracked = new List<Transform>();
        readonly Dictionary<Transform, Vector3> lastPos = new Dictionary<Transform, Vector3>();
        readonly List<Vector3> travelled = new List<Vector3>();
        readonly Dictionary<Type, MethodInfo> telMethods = new Dictionary<Type, MethodInfo>();
        // (sequence, message) of recent game log lines; waitlog looks at lines since the previous step began, so a line the
        // game logs in reaction to the step just before (click @Start; waitlog LEVEL START) is not missed.
        readonly List<KeyValuePair<long, string>> recentLogs = new List<KeyValuePair<long, string>>();
        long logSeq, stepStartSeq, prevStepSeq;

        // virtual devices and their desired state
        Keyboard kb; Mouse mouse; Gamepad pad;
        readonly HashSet<Key> keysDown = new HashSet<Key>();
        bool keysDirty;
        Vector2 mousePos, lookPerFrame, scrollOnce; bool lmb, rmb, mmb, mouseDirty; int lookFrames;
        Vector2 lStick, rStick; float lTrig, rTrig; readonly HashSet<GamepadButton> padDown = new HashSet<GamepadButton>(); bool padDirty;

        bool AnyInput => keysDown.Count > 0 || lmb || rmb || mmb || lookFrames > 0 || lStick.sqrMagnitude > 0.01f ||
                         rStick.sqrMagnitude > 0.01f || lTrig > 0.05f || rTrig > 0.05f || padDown.Count > 0;

        // Mute the player before the first scene starts music, without changing user
        // settings or pausing the audio clock used by crossfades and voice tests.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        [Preserve]
        static void MuteCommandLineTests()
        {
            var args = Environment.GetCommandLineArgs();
            if (Arg(args, "-qaSteps") != null || Arg(args, "-qaStepsFile") != null)
                AudioListener.volume = 0f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        [Preserve]
        static void Boot()
        {
            var a = Environment.GetCommandLineArgs();
            string s = Arg(a, "-qaSteps"), f = Arg(a, "-qaStepsFile");
            if (s == null && f != null && File.Exists(f)) s = File.ReadAllText(f);
            if (s == null) return;
            float.TryParse(Arg(a, "-qaTel") ?? "0.25", NumberStyles.Float, IC, out var tel);
            float.TryParse(Arg(a, "-qaTimeout") ?? "0", NumberStyles.Float, IC, out var to);
            Begin(s, Arg(a, "-qaOut"), Arg(a, "-qaTrack"), tel, to, !a.Contains("-qaStay"));
        }

        /// <summary>Start a step script from code (e.g. Editor Play mode). Returns the runner.</summary>
        public static QaPlaytest Run(string stepScript, string outputDir = null, string track = null, bool quit = false)
            => Begin(stepScript, outputDir, track, 0.25f, 0f, quit);

        static QaPlaytest Begin(string s, string o, string track, float tel, float timeout, bool quit)
        {
            AudioListener.volume = 0f; // Also covers programmatic QaPlaytest.Run.
            if (active != null) Destroy(active.gameObject);
            var go = new GameObject("QaPlaytest");
            DontDestroyOnLoad(go);
            var q = go.AddComponent<QaPlaytest>();
            q.steps = s; q.trackSpec = track; q.quitAtEnd = quit; q.timeoutSec = timeout;
            q.telEvery = tel > 0.02f ? tel : 0.25f;
            q.outDir = string.IsNullOrEmpty(o)
                ? Path.Combine(Application.persistentDataPath, "QA", DateTime.Now.ToString("yyyyMMdd-HHmmss", IC)) : o;
            active = q;
            return q;
        }

        static string Arg(string[] a, string name)
        {
            for (int i = 0; i < a.Length - 1; i++)
                if (string.Equals(a[i], name, StringComparison.OrdinalIgnoreCase)) return a[i + 1];
            return null;
        }

        void Awake() { Application.logMessageReceived += OnLog; }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            RestoreClock();
            ReleaseAll();
            foreach (InputDevice d in new InputDevice[] { kb, mouse, pad })
                if (d != null && d.added) InputSystem.RemoveDevice(d);
            qaLog?.Flush(); telLog?.Flush();
            if (active == this) active = null;
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(outDir);
            qaLog = new StreamWriter(Path.Combine(outDir, "qa.log"), false, new UTF8Encoding(false)) { AutoFlush = true };
            telLog = new StreamWriter(Path.Combine(outDir, "tel.log"), false, new UTF8Encoding(false)) { AutoFlush = true };
            Q($"AUDIO listener_volume={AudioListener.volume}");
            Application.runInBackground = true;   // keep playing while another window has focus
            try
            {
                var st = Object.Instantiate(InputSystem.settings);   // a copy: never edits the project's settings asset
                st.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings = st;
            }
            catch (Exception e) { Q("WARN input settings not changed: " + e.Message); }
            // Keep a long unattended playtest deterministic even if a physical device is touched.
            foreach (var device in InputSystem.devices.ToArray())
                if (device is Keyboard || device is Mouse || device is Gamepad) InputSystem.DisableDevice(device);
            kb = InputSystem.AddDevice<Keyboard>("QA Keyboard");
            Q(string.Format(IC, "READY unity={0} platform={1} scene={2} screen={3}x{4} batchmode={5} out={6}",
                Application.unityVersion, Application.platform, SceneManager.GetActiveScene().name, Screen.width, Screen.height,
                Application.isBatchMode, outDir));
            if (Application.isBatchMode) Q("WARN batch mode renders nothing: shots will be black or missing; run the player windowed");
            Resolve();
            lastFrameT = Time.unscaledTime;
            var list = Parse(steps);
            float t0 = Time.unscaledTime;
            for (int i = 0; i < list.Count; i++)
            {
                stepNo = i + 1;
                if (timeoutSec > 0 && Time.unscaledTime - t0 > timeoutSec) { Q("TIMEOUT after " + timeoutSec + " s"); break; }
                Q(string.Format(IC, "STEP {0}/{1} t={2:F2} frame={3} scene={4} :: {5}", i + 1, list.Count,
                    Time.unscaledTime - t0, Time.frameCount, SceneManager.GetActiveScene().name, list[i]));
                lock (recentLogs) { prevStepSeq = stepStartSeq; stepStartSeq = logSeq + 1; }
                IEnumerator e = null;
                try { e = Exec(list[i]); }
                catch (Exception ex) { Q("ERROR step '" + list[i] + "': " + ex.Message); }
                if (e != null)
                {
                    while (true)
                    {
                        object cur;
                        try { if (!e.MoveNext()) break; cur = e.Current; }
                        catch (Exception ex) { Q("ERROR step '" + list[i] + "': " + ex.GetType().Name + ": " + ex.Message); break; }
                        yield return cur;
                    }
                }
                if (quitRequested) break;
            }
            if (filming) yield return new WaitWhile(() => filming);
            RestoreClock();
            ReleaseAll();
            yield return null;
            Q($"AUDIO listener_volume={AudioListener.volume}");
            Q(string.Format(IC, "PERF frames={0} avg_fps={1:F1} worst_frame_ms={2:F0}", framesTotal,
                framesTotal > 0 ? framesTotal / Mathf.Max(0.001f, sumFrame) : 0, worstFrame * 1000));
            Q(string.Format(IC, "DONE steps={0} shots={1} errors_logged={2} frames={3}", list.Count, shotN, errorsSeen, Time.frameCount));
            qaLog.Flush(); telLog.Flush();
            if (quitAtEnd && !Application.isEditor) { yield return null; Application.Quit(); }
        }

        bool quitRequested;
        Component watchHealth;
        PropertyInfo watchCurrent;
        double enteredAt, enteredSim;
        bool filming;
        int fightFps;
        float previousDelta;

        void RestoreClock()
        {
            if (fightFps == 0) return;
            Time.captureDeltaTime = previousDelta;
            fightFps = 0;
        }

        // Watch one encounter from the first controllable frame. Keep the observer in
        // the QA assembly and read health immediately, before the post-room draft.
        void WatchFight()
        {
            watchHealth = GameObject.FindGameObjectWithTag("Player").GetComponent("Health");
            watchCurrent = watchHealth.GetType().GetProperty("Current");
            enteredAt = -1;
        }

        void FightEvent(string msg)
        {
            string kind;
            if (msg.StartsWith("ROOM ENTERED "))
            {
                enteredAt = Time.unscaledTimeAsDouble;
                enteredSim = Time.timeAsDouble;
                kind = "start";
            }
            else if (enteredAt < 0) return;
            else if (msg.StartsWith("HIT FEEDBACK:")) kind = "hit";
            else if (msg.StartsWith("MELEE OVERLAP:")) kind = "overlap";
            else if (msg.StartsWith("ENEMY REWARD:") && msg.EndsWith("remaining=0")) kind = "clear";
            else return;
            float hp = (float)watchCurrent.GetValue(watchHealth);
            qaLog.WriteLine(string.Format(IC, "FIGHT {0} real={1:F3} game={2:F3} hp={3:F3}",
                kind, Time.unscaledTimeAsDouble-enteredAt, Time.timeAsDouble-enteredSim, hp));
            if (kind == "clear" || hp <= 0f) watchHealth = null;
        }

        static List<string> Parse(string s)
        {
            // steps end at ';' or a new line; a ';' inside "..." (or a '...' that starts a word) does not end one. A line whose
            // quote never closes is split at every ';'.
            var r = new List<string>();
            foreach (var line in s.Replace("\r", "\n").Split('\n'))
            {
                var parts = new List<string>(); var cur = new StringBuilder(); char q = '\0';
                foreach (char ch in line)
                {
                    if (q != '\0') { if (ch == q) q = '\0'; cur.Append(ch); continue; }
                    if (ch == ';') { parts.Add(cur.ToString()); cur.Clear(); continue; }
                    if (ch == '"' || (ch == '\'' && (cur.Length == 0 || char.IsWhiteSpace(cur[cur.Length - 1])))) q = ch;
                    cur.Append(ch);
                }
                parts.Add(cur.ToString());
                if (q != '\0') parts = line.Split(';').ToList();
                foreach (var p in parts) { var t = p.Trim(); if (t.Length > 0 && !t.StartsWith("#")) r.Add(t); }
            }
            return r;
        }

        // Opt-in QA only. No captures, telemetry scans or file writes in the sample loop.
        // Measure wall time so that combat hit-stop cannot look like a fast frame.
        IEnumerator CheckPrimary()
        {
            EnsureMouse();
            int previousLimit = Application.targetFrameRate;
            int previousSync = QualitySettings.vSyncCount;
            double pressedAt = -1;
            int impacts = 0;
            void Observe(string message, string stack, LogType type)
            {
                if (message.StartsWith("HERO ABILITY CAST:", StringComparison.Ordinal))
                    pressedAt = Time.realtimeSinceStartupAsDouble;
                if (message.StartsWith("HERO IMPACT:", StringComparison.Ordinal)) ++impacts;
            }
            var idle = new List<double>(4096);
            var active = new List<double>(4096);
            var impact = new List<double>(2048);
            float oldTel = nextTel, oldResolve = nextResolve;
            try
            {
                Application.logMessageReceived += Observe;
                nextTel = nextResolve = float.PositiveInfinity;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                mousePos = new Vector2(Screen.width * .5f, Screen.height * .5f);
                double start = Time.realtimeSinceStartupAsDouble, last = start;
                bool clicked = false;
                while (last - start < 2.15)
                {
                    yield return null;
                    double now = Time.realtimeSinceStartupAsDouble;
                    double ms = (now - last) * 1000;
                    if (!clicked && last - start >= .25) idle.Add(ms);
                    if (pressedAt >= 0)
                    {
                        double age = last - pressedAt;
                        if (age < .86) active.Add(ms);
                        if (age >= .16 && age <= .32) impact.Add(ms);
                    }
                    if (!clicked && now - start >= 1.15)
                    {
                        rmb = mouseDirty = clicked = true;
                    }
                    else if (rmb && now - start >= 1.24)
                    {
                        rmb = false;
                        mouseDirty = true;
                    }
                    last = now;
                }
            }
            finally
            {
                Application.logMessageReceived -= Observe;
                rmb = false;
                mouseDirty = true;
                nextTel = oldTel;
                nextResolve = oldResolve;
                QualitySettings.vSyncCount = previousSync;
                Application.targetFrameRate = previousLimit;
            }

            if (idle.Count < 4 || active.Count < 4 || impact.Count < 1)
            {
                Q("ERROR not enough frames or primary skill did not fire");
                yield break;
            }
            string Summary(string label, List<double> frames)
            {
                frames.Sort();
                return string.Format(IC, "{0}  n={1} mean_fps={2:F1} median_ms={3:F3} p95_ms={4:F3} max_ms={5:F3}",
                    label, frames.Count, 1000 / frames.Average(), frames[frames.Count / 2],
                    frames[(int)Math.Ceiling(.95 * frames.Count) - 1], frames[frames.Count - 1]);
            }
            File.WriteAllLines(Path.Combine(outDir, "RMB.txt"), new[]
            {
                $"CubeRift {Application.version} | {Application.platform} | {SystemInfo.graphicsDeviceType} | {Screen.width}x{Screen.height}",
                $"First primary skill, no frame limit, audio muted. Enemy hits = {impacts}.",
                Summary("Before", idle), Summary("Attack", active), Summary("Impact window", impact),
                $"GPU: {SystemInfo.graphicsDeviceName}",
                $"Frames over 16.67 ms: before={idle.Count(ms => ms > 1000d/60)} attack={active.Count(ms => ms > 1000d/60)}",
                impacts == 0 ? "No target was hit. Do not compare this sample with a full contact run." :
                    "One sample. Frame times include rendering, simulation and OS scheduling."
            });
            Q("RMB report saved");
        }

        // ---------------------------------------------------------------- per frame: input state + telemetry
        void Update()
        {
            if (AudioListener.volume > 0f)
            {
                AudioListener.volume = 0f;
                Q("ERROR audio output was re-enabled during QA");
            }
            float dt = Time.unscaledDeltaTime;
            if (framesTotal > 2) { worstFrame = Mathf.Max(worstFrame, dt); }
            sumFrame += dt; framesTotal++;
            if (keysDirty && kb != null) { InputSystem.QueueStateEvent(kb, new KeyboardState(keysDown.ToArray())); keysDirty = false; }
            if (mouse != null && (mouseDirty || lookFrames > 0))
            {
                var ms = new MouseState { position = mousePos, delta = lookFrames > 0 ? lookPerFrame : Vector2.zero, scroll = scrollOnce }
                    .WithButton(MouseButton.Left, lmb).WithButton(MouseButton.Right, rmb).WithButton(MouseButton.Middle, mmb);
                InputSystem.QueueStateEvent(mouse, ms);
                scrollOnce = Vector2.zero; mouseDirty = lookFrames > 0;
                if (lookFrames > 0) lookFrames--;
            }
            if (pad != null && padDirty)
            {
                var gs = new GamepadState { leftStick = lStick, rightStick = rStick, leftTrigger = lTrig, rightTrigger = rTrig };
                foreach (var b in padDown) gs = gs.WithButton(b);
                InputSystem.QueueStateEvent(pad, gs);
                padDirty = false;
            }
            if (Time.unscaledTime >= nextResolve) Resolve();
            if (Time.unscaledTime >= nextTel) { nextTel = Time.unscaledTime + telEvery; Tel(); }
        }

        void ReleaseAll()
        {
            if (keysDown.Count > 0) { keysDown.Clear(); keysDirty = true; }
            if (lmb || rmb || mmb) { lmb = rmb = mmb = false; mouseDirty = true; }
            lookFrames = 0;
            if (pad != null) { lStick = rStick = Vector2.zero; lTrig = rTrig = 0; padDown.Clear(); padDirty = true; }
            if (kb != null && keysDirty) { InputSystem.QueueStateEvent(kb, new KeyboardState()); keysDirty = false; }
        }

        // ---------------------------------------------------------------- logging
        void Q(string line)
        {
            // OnLog skips our own messages: count failed QA commands here.
            if (line.StartsWith("ERROR ", StringComparison.Ordinal)) errorsSeen++;
            string l = "QA " + line;
            try { qaLog?.WriteLine(l); } catch { }
            Debug.Log(l);
        }

        void OnLog(string msg, string stack, LogType type)
        {
            if (msg == null || msg.StartsWith("QA ")) return;
            if (watchHealth != null) FightEvent(msg);
            if (msg.StartsWith("TEL ")) { try { telLog?.WriteLine(msg); } catch { } return; }
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                errorsSeen++;
                if (errorsSeen <= 30)
                {
                    string first = (stack ?? "").Split('\n').FirstOrDefault(x => x.Trim().Length > 0) ?? "";
                    try { qaLog?.WriteLine("QA SEEN-" + type.ToString().ToUpperInvariant() + " " + Clip(msg, 300) + (first.Length > 0 ? "  @ " + Clip(first.Trim(), 160) : "")); } catch { }
                }
            }
            lock (recentLogs) { recentLogs.Add(new KeyValuePair<long, string>(++logSeq, msg)); if (recentLogs.Count > 400) recentLogs.RemoveRange(0, 100); }
        }

        static string Clip(string s, int n) => s == null ? "" : (s.Length > n ? s.Substring(0, n) + "..." : s).Replace('\n', ' ').Replace('\r', ' ');

        // ---------------------------------------------------------------- tracked objects and telemetry
        void Resolve()
        {
            nextResolve = Time.unscaledTime + (tracked.Count == 0 || Time.unscaledTime < 15f ? 1.5f : 6f);
            var found = new List<Transform>();
            var spec = string.IsNullOrWhiteSpace(trackSpec) ? "tag:Player" : trackSpec;
            Transform[] all = null;
            foreach (var tok0 in spec.Split(','))
            {
                var tok = tok0.Trim();
                if (tok.Length == 0) continue;
                if (tok.StartsWith("tag:", StringComparison.OrdinalIgnoreCase))
                {
                    try { foreach (var g in GameObject.FindGameObjectsWithTag(tok.Substring(4))) found.Add(g.transform); }
                    catch (UnityException) { }
                    continue;
                }
                if (all == null) all = FindAll<Transform>();
                bool prefix = tok.EndsWith("*");
                string n = prefix ? tok.Substring(0, tok.Length - 1) : tok;
                foreach (var t in all)
                    if (prefix ? t.name.StartsWith(n, StringComparison.OrdinalIgnoreCase) : string.Equals(t.name, n, StringComparison.OrdinalIgnoreCase))
                        found.Add(t);
            }
            // keep the top-most match of a hierarchy (a character, not its bones)
            var set = new HashSet<Transform>(found);
            tracked.Clear();
            foreach (var t in found)
            {
                bool child = false;
                for (var p = t.parent; p != null; p = p.parent) if (set.Contains(p)) { child = true; break; }
                if (!child && !tracked.Contains(t)) tracked.Add(t);
                if (tracked.Count >= 16) break;
            }
        }

        bool IsTracked(Transform t)
        {
            foreach (var r in tracked) if (r != null && (t == r || t.IsChildOf(r))) return true;
            return false;
        }

        void Tel()
        {
            float now = Time.time;
            for (int i = 0; i < tracked.Count; i++)
            {
                var t = tracked[i];
                if (t == null) continue;
                var p = t.position;
                float v = Speed(t, p);
                lastPos[t] = p;
                if (i == 0 && (travelled.Count == 0 || (travelled[travelled.Count - 1] - p).sqrMagnitude > 1f)) travelled.Add(p);
                var sb = new StringBuilder();
                sb.AppendFormat(IC, "TEL t={0:F2} who={1} x={2:F2} y={3:F2} z={4:F2} v={5:F2} yaw={6:F0}", now, t.name.Replace(' ', '_'), p.x, p.y, p.z, v, t.eulerAngles.y);
                if (i == 0) sb.Append(AnyInput ? " in=1" : " in=0");
                var extra = Extra(t);
                if (!string.IsNullOrEmpty(extra)) sb.Append(' ').Append(extra.Replace('\n', ' '));
                try { telLog?.WriteLine(sb.ToString()); } catch { }
            }
        }

        float Speed(Transform t, Vector3 p)
        {
#if QA_HAS_PHYSICS
            var rb = t.GetComponentInChildren<Rigidbody>();
            if (rb != null)
#if UNITY_6000_0_OR_NEWER
                return rb.linearVelocity.magnitude;
#else
                return rb.velocity.magnitude;
#endif
            var cc = t.GetComponent<CharacterController>();
            if (cc != null) return cc.velocity.magnitude;
#endif
#if QA_HAS_PHYSICS2D
            var rb2 = t.GetComponentInChildren<Rigidbody2D>();
            if (rb2 != null)
#if UNITY_6000_0_OR_NEWER
                return rb2.linearVelocity.magnitude;
#else
                return rb2.velocity.magnitude;
#endif
#endif
            return lastPos.TryGetValue(t, out var lp) ? (p - lp).magnitude / Mathf.Max(0.001f, telEvery) : 0f;
        }

        string Extra(Transform t)
        {
            foreach (var c in t.GetComponents<MonoBehaviour>())
            {
                if (c == null) continue;
                var ty = c.GetType();
                if (!telMethods.TryGetValue(ty, out var m))
                {
                    m = ty.GetMethod("QaTel", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
                    if (m != null && m.ReturnType != typeof(string)) m = null;
                    telMethods[ty] = m;
                }
                if (m != null) { try { return (string)m.Invoke(c, null); } catch (Exception e) { return "qatel_error=" + e.GetType().Name; } }
            }
            return null;
        }

        // ---------------------------------------------------------------- steps
        static float F(string s) => float.Parse(s, NumberStyles.Float, IC);

        IEnumerator Exec(string step)
        {
            var w = Split(step);
            string c = w[0].ToLowerInvariant();
            switch (c)
            {
                case "wait": return WaitSec(F(w[1]));
                case "waitlog": return WaitLog(Rest(step, 1, w.Length > 2 && IsNum(w[w.Length - 1]) ? 1 : 0), w.Length > 2 && IsNum(w[w.Length - 1]) ? F(w[w.Length - 1]) : 30f);
                case "waitscene": return WaitScene(w[1], w.Length > 2 ? F(w[2]) : 60f);
                case "rmbcheck": return CheckPrimary();
                case "timescale": Time.timeScale = F(w[1]); return null;
                case "scene": SceneManager.LoadScene(w[1]); return WaitFrames(3);
                case "log": Q("NOTE " + Rest(step, 1, 0)); return null;
                case "shot": return Shot(w.Length > 1 ? w[1] : "shot");
                case "shots": return Shots(int.Parse(w[1], IC), F(w[2]), w.Length > 3 ? w[3] : "seq");
                case "record": return Record(F(w[1]), F(w[2]), w.Length > 3 ? w[3] : "clip");
                case "film": // Record while normal keyboard / mouse steps continue.
                    if (filming) throw new InvalidOperationException("Film already in progress");
                    StartCoroutine(Film(Mathf.Clamp(F(w[1]), .1f, 30f),
                        Mathf.Clamp(int.Parse(w[2], IC), 12, 60), w.Length > 3 ? w[3] : "clip"));
                    return null;
                case "endfilm": return new WaitWhile(() => filming);
                case "fightwatch":
                    if (filming) throw new InvalidOperationException("Set up fightwatch before film");
                    RestoreClock();
                    if (w.Length > 1)
                    {
                        previousDelta = Time.captureDeltaTime;
                        fightFps = Mathf.Clamp(int.Parse(w[1], IC), 12, 120);
                        Time.captureFramerate = fightFps;
                    }
                    WatchFight();
                    return null;
                case "key": return PressKeys(w.Skip(1).Select(ParseKey).ToArray(), 0.12f);
                case "down": SetKey(ParseKey(w[1]), true); return WaitFrames(1);
                case "up": SetKey(ParseKey(w[1]), false); return WaitFrames(1);
                case "hold": return Moving(PressKeys(new[] { ParseKey(w[1]) }, F(w[2])), step);
                case "mouse": EnsureMouse(); mousePos = ScreenPt(w[1], w[2]); mouseDirty = true; return WaitFrames(2);
                case "click": return Click(step, w, false);
                case "rclick": return Click(step, w, true);
                case "mdown": EnsureMouse(); lmb = true; mouseDirty = true; return WaitFrames(2);
                case "mup": EnsureMouse(); lmb = false; mouseDirty = true; return WaitFrames(2);
                case "mmdown": EnsureMouse(); mmb = true; mouseDirty = true; return WaitFrames(2);
                case "mmup": EnsureMouse(); mmb = false; mouseDirty = true; return WaitFrames(2);
                case "look": return Look(F(w[1]), F(w[2]), w.Length > 3 ? F(w[3]) : 0.3f);
                case "scroll": EnsureMouse(); scrollOnce = new Vector2(0, F(w[1])); mouseDirty = true; return WaitFrames(2);
                case "stick": return w.Length > 4 ? Moving(Stick(w[1], F(w[2]), F(w[3]), F(w[4])), step) : Stick(w[1], F(w[2]), F(w[3]), -1f);
                case "trigger": return w.Length > 3 ? Moving(Trigger(w[1], F(w[2]), F(w[3])), step) : Trigger(w[1], F(w[2]), -1f);
                case "pad": return PadButton(ParsePad(w[1]), 0.12f);
                case "padhold": return Moving(PadButton(ParsePad(w[1]), F(w[2])), step);
                case "tel": Tel(); return null;
                case "memory": MemorySnapshot(); return null;
                case "riftclear": return RiftClear();
                case "bossdamage": return BossDamage(w.Length > 1 ? F(w[1]) : 0f);
                case "riftprobe": return RiftProbe(w.Length > 1 ? w[1] : "status");
                case "playerdamage": return PlayerDamage(w.Length > 1 ? F(w[1]) : 0f);
                case "riftenter": return RiftEnter();
                case "riftelite": return RiftElite(w.Length > 1 ? Rest(step, 1, 0) : null);
                case "riftsquad": return RiftSquad();
                case "riftprop": return RiftProp(w.Length > 1 && string.Equals(w[1], "isolated", StringComparison.OrdinalIgnoreCase));
                case "rifthazard": return RiftHazard();
                case "riftrecovery": return RiftRecovery();
                case "riftgrant": return RiftGrant(w.Length > 1 ? w[1] : null);
                case "riftmetagrant": return RiftMetaGrant(w.Length > 1 ? w[1] : null);
                case "riftmetareset": return RiftMetaReset();
                case "audit": return Audit(w);
                case "quit": quitRequested = true; return null;
                default: Q("ERROR unknown step '" + step + "'"); return null;
            }
        }

        static bool IsNum(string s) => float.TryParse(s, NumberStyles.Float, IC, out _);

        // Opt-in only. Enumerating all native objects allocates and skews frame timings.
        void MemorySnapshot()
        {
            var meshes = Resources.FindObjectsOfTypeAll<Mesh>();
            int voxelCount = 0;
            long voxelBytes = 0;
            foreach (var mesh in meshes)
            {
                if (!mesh.name.StartsWith("CubeRift_VoxelUV_", StringComparison.Ordinal)) continue;
                voxelCount++;
                voxelBytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mesh);
            }
            Q($"MEMORY objects={Resources.FindObjectsOfTypeAll<GameObject>().Length} " +
              $"materials={Resources.FindObjectsOfTypeAll<Material>().Length} meshes={meshes.Length} " +
              $"voxel_meshes={voxelCount} voxel_kib={voxelBytes / 1024} " +
              $"nav={Resources.FindObjectsOfTypeAll<UnityEngine.AI.NavMeshData>().Length} " +
              $"combined={meshes.Count(m => m.name.StartsWith("Combined Mesh", StringComparison.Ordinal))} " +
              $"textures={Resources.FindObjectsOfTypeAll<Texture>().Length} " +
              $"sources={Resources.FindObjectsOfTypeAll<AudioSource>().Length} " +
              $"managed_kib={GC.GetTotalMemory(false) / 1024} " +
              $"unity_kib={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1024}");
        }

        IEnumerator RiftClear()
        {
            int defeated = 0;
            foreach (MonoBehaviour unit in FindAll<MonoBehaviour>().Where(x => x != null && x.GetType().Name == "EnemyUnit"))
            {
                Component health = unit.GetComponent("Health");
                if (health == null) continue;
                PropertyInfo dead = health.GetType().GetProperty("IsDead");
                if (dead != null && (bool)dead.GetValue(health, null)) continue;
                PropertyInfo maximum = health.GetType().GetProperty("Maximum");
                MethodInfo damage = health.GetType().GetMethod("TakeDamage", BindingFlags.Instance | BindingFlags.Public);
                if (maximum == null || damage == null) continue;
                damage.Invoke(health, new object[] { (float)maximum.GetValue(health, null) });
                defeated++;
            }
            Q("RIFT QA defeated=" + defeated + " (QA-only accelerated room clear)");
            yield return null;
        }

        IEnumerator BossDamage(float amount)
        {
            MonoBehaviour boss = FindAll<MonoBehaviour>().FirstOrDefault(x => x != null && x.GetType().Name == "BossBrain");
            if (boss == null) { Q("ERROR bossdamage: BossBrain not found"); yield break; }
            Component health = boss.GetComponent("Health");
            PropertyInfo dead = health.GetType().GetProperty("IsDead");
            PropertyInfo current = health.GetType().GetProperty("Current");
            MethodInfo damage = health.GetType().GetMethod("TakeDamage", BindingFlags.Instance | BindingFlags.Public);
            if (amount <= 0f || dead == null || current == null || damage == null)
            {
                Q("ERROR bossdamage: expected positive damage and a valid boss Health");
                yield break;
            }
            if ((bool)dead.GetValue(health, null)) { Q("ERROR bossdamage: boss is already dead"); yield break; }
            try
            {
                damage.Invoke(health, new object[] { amount });
            }
            catch (TargetInvocationException ex)
            {
                Exception cause = ex.InnerException ?? ex;
                Debug.LogException(cause, boss);
                Q($"ERROR bossdamage: {cause.GetType().Name}: {cause.Message}\n{cause.StackTrace}");
                yield break;
            }
            Q($"BOSS QA damage={amount:0.0} hp={current.GetValue(health, null)} (phase setup, not a combat clear)");
            yield return null;
        }

        IEnumerator RiftProbe(string action)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            var health = player.GetComponent("Health");
            var hero = player.GetComponent("WarriorController");
            if (action == "endDodgeProtection")
            {
                // QA only. Allow lethal damage before the slow-motion timer expires.
                health.GetType().GetProperty("Invulnerable").SetValue(health, false);
                yield break;
            }
            if (action == "enemyHit")
            {
                health.GetType().GetMethod("TakeEnemyDamage", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(health, new object[] { 10f });
                yield break;
            }
            if (action == "bossShield")
            {
                var boss = FindAll<MonoBehaviour>().First(x => x != null && x.GetType().Name == "BossBrain");
                var target = boss.GetComponent("Health");
                var added = target.GetType().GetMethod("AddShield").Invoke(target, new object[] { 55f, 10f });
                Q($"BOSS QA shield=55 added={added}");
                yield break;
            }
            if (action == "numbers")
            {
                var layer = GameObject.Find("CombatNumbers");
                var labels = layer == null ? Array.Empty<string>() : layer.GetComponentsInChildren<MonoBehaviour>()
                    .Where(c => c != null && c.isActiveAndEnabled && c.GetType().Name == "TextMeshProUGUI")
                    .Select(c => (string)c.GetType().GetProperty("text").GetValue(c)).ToArray();
                Q("NUMBERS [" + string.Join(", ", labels) + "]");
                yield break;
            }
            if (action == "burst")
            {
                // In the isolated QA scene, exercise overflow and reuse without relying on enemy AI.
                var effect = typeof(CubeRift.HeroAbilityEffect);
                var material = player.GetComponentInChildren<MeshRenderer>().sharedMaterial;
                var audio = FindAll<MonoBehaviour>().First(x => x != null && x.GetType().Name == "DimensionAudioController");
                var impact = audio.GetType().GetMethod("OnProjectileImpact", BindingFlags.Instance | BindingFlags.NonPublic);
                var status = audio.GetType().GetMethod("QaTel");
                for (int i = 0; i < 8; ++i)
                {
                    Vector3 position = player.transform.position + Vector3.right * (i - 4);
                    CubeRift.HeroAbilityEffect.Spawn(position, 0.6f, material, Color.white, 0.25f);
                    impact.Invoke(audio, new object[] { position, true });
                }
                var live = Resources.FindObjectsOfTypeAll(effect);
                Q($"BURST live={live.Length} {status.Invoke(audio, null)}");
                yield return WaitSec(0.5f);
                var idle = Resources.FindObjectsOfTypeAll(effect);
                int reused = idle.Count(obj => live.Contains(obj) && !((Component)obj).gameObject.activeSelf);
                Q($"BURST idle={idle.Length} retained={reused}");
                yield break;
            }
            if (action == "island")
            {
                var island = GameObject.Find("SafeIsland");
                var controller = player.GetComponent<CharacterController>();
                controller.enabled = false;
                player.transform.position = island.transform.position + Vector3.up * 0.45f;
                controller.enabled = true;
            }
            else if (action != "status")
            {
                var drop = health.GetType().Assembly.GetType("CubeRift.DropSystem");
                var spawn = drop.GetMethod("Spawn", BindingFlags.Static | BindingFlags.NonPublic);
                var kind = Enum.Parse(spawn.GetParameters()[1].ParameterType, action);
                spawn.Invoke(null, new object[] { player.transform.position, kind, health });
            }
            yield return null;
            object Read(Component c, string key) => c.GetType().GetProperty(key).GetValue(c);
            Q($"RIFT PROBE {action} scale={Time.timeScale} hp={Read(health,"Current")} damage={Read(hero,"AttackDamage")} speed={Read(hero,"MoveSpeed")}");
        }

        IEnumerator PlayerDamage(float amount)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            Component health = player != null ? player.GetComponent("Health") : null;
            PropertyInfo current = health != null ? health.GetType().GetProperty("Current") : null;
            MethodInfo damage = health != null ? health.GetType().GetMethod("TakeDamage", BindingFlags.Instance | BindingFlags.Public) : null;
            if (amount <= 0f || current == null || damage == null)
            {
                Q("ERROR playerdamage: expected positive damage and a valid player Health");
                yield break;
            }
            try
            {
                damage.Invoke(health, new object[] { amount });
            }
            catch (TargetInvocationException ex)
            {
                Exception cause = ex.InnerException ?? ex;
                Debug.LogException(cause, health);
                Q($"ERROR playerdamage: {cause.GetType().Name}: {cause.Message}\n{cause.StackTrace}");
                yield break;
            }
            Q($"PLAYER QA damage={amount:0.0} hp={current.GetValue(health, null)} (route recovery setup)");
            yield return null;
        }

        IEnumerator RiftEnter()
        {
            MonoBehaviour run = FindAll<MonoBehaviour>().FirstOrDefault(x => x != null && x.GetType().Name == "RiftRunController");
            if (run == null) { Q("ERROR riftenter: RiftRunController not found"); yield break; }
            MethodInfo enterExit = run.GetType().GetMethod("EnterExit", BindingFlags.Instance | BindingFlags.Public);
            MethodInfo enterPortal = run.GetType().GetMethod("EnterPortal", BindingFlags.Instance | BindingFlags.Public);
            enterExit?.Invoke(run, null);
            enterPortal?.Invoke(run, null);
            Q("RIFT QA requested active room transition");
            yield return null;
        }

        IEnumerator RiftSquad()
        {
            MonoBehaviour run = FindAll<MonoBehaviour>().FirstOrDefault(x => x != null && x.GetType().Name == "RiftRunController");
            if (run == null) { Q("ERROR riftsquad: RiftRunController not found"); yield break; }
            MethodInfo prepare = run.GetType().GetMethod("PrepareQaSquad", BindingFlags.Instance | BindingFlags.Public);
            if (prepare == null) { Q("ERROR riftsquad: PrepareQaSquad not found"); yield break; }
            prepare.Invoke(run, null);
            Q("SQUAD QA deterministic encounter prepared; setup only, attacks and damage are not simulated by this command");
            yield return null;
        }

        IEnumerator RiftProp(bool isolateFromEnemies)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            MonoBehaviour prop = FindAll<MonoBehaviour>().FirstOrDefault(x => x != null &&
                x.GetType().Name == "DestructibleProp" && x.GetComponent("Health") is Component health &&
                health.GetType().GetProperty("IsDead")?.GetValue(health, null) is bool dead && !dead);
            if (player == null || prop == null)
            {
                Q("ERROR riftprop: living player and DestructibleProp are required");
                yield break;
            }

            int isolatedEnemies = 0;
            if (isolateFromEnemies)
            {
                foreach (MonoBehaviour unit in FindAll<MonoBehaviour>().Where(x => x != null && x.GetType().Name == "EnemyUnit"))
                {
                    unit.gameObject.SetActive(false);
                    isolatedEnemies++;
                }
                MonoBehaviour targetLock = player.GetComponents<MonoBehaviour>()
                    .FirstOrDefault(x => x != null && x.GetType().Name == "TargetLockController");
                targetLock?.GetType().GetMethod("RefreshEnemies", BindingFlags.Instance | BindingFlags.Public)
                    ?.Invoke(targetLock, null);
            }

            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            Vector3 target = prop.transform.position;
            player.transform.position = target + new Vector3(0f, 0.08f, 1.85f);
            Vector3 facing = target - player.transform.position;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.001f) player.transform.rotation = Quaternion.LookRotation(facing.normalized, Vector3.up);
            if (controller != null) controller.enabled = true;
            Q($"PROP QA positioned for a real attack target={prop.name} player={player.transform.position} isolated_enemies={isolatedEnemies} (setup only, no damage or rewards applied)");
            yield return null;
        }

        IEnumerator RiftHazard()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            MonoBehaviour system = FindAll<MonoBehaviour>().FirstOrDefault(x => x != null && x.GetType().Name == "ArenaHazardSystem");
            MonoBehaviour enemy = FindAll<MonoBehaviour>().FirstOrDefault(x => x != null && x.GetType().Name == "EnemyUnit" &&
                x.GetComponent("Health") is Component health &&
                health.GetType().GetProperty("IsDead")?.GetValue(health, null) is bool dead && !dead);
            FieldInfo zonesField = system != null ? system.GetType().GetField("zones", BindingFlags.Instance | BindingFlags.NonPublic) : null;
            IList zones = zonesField?.GetValue(system) as IList;
            if (player == null || system == null || enemy == null || zones == null || zones.Count == 0)
            {
                Q("ERROR rifthazard: player, living enemy and at least one hazard zone are required");
                yield break;
            }

            object zone = zones[0];
            Type zoneType = zone.GetType();
            zoneType.GetField("Phase", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                ?.SetValue(zone, Enum.Parse(zoneType.GetField("Phase", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).FieldType, "Warning"));
            float warning = (float)zoneType.GetField("WarningDuration", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(zone);
            zoneType.GetField("PhaseTime", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                ?.SetValue(zone, warning - 0.35f);
            Transform root = ((Transform)zoneType.GetField("Root", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(zone));
            Vector3 position = root.position;
            position.y = 0.08f;

            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            player.transform.position = position;
            if (controller != null) controller.enabled = true;
            Component agent = enemy.GetComponent("NavMeshAgent");
            MethodInfo warp = agent?.GetType().GetMethod("Warp", BindingFlags.Instance | BindingFlags.Public);
            if (warp != null) warp.Invoke(agent, new object[] { position });
            else enemy.transform.position = position;
            Q($"HAZARD QA positioned player and {enemy.name} in {root.name}; warning remains 0.35 s (setup only, pulse damage is realtime)");
            yield return null;
        }

        IEnumerator RiftRecovery()
        {
            MonoBehaviour run = FindAll<MonoBehaviour>().FirstOrDefault(x => x != null && x.GetType().Name == "RiftRunController");
            MethodInfo select = run?.GetType().GetMethod("SelectRoute", BindingFlags.Instance | BindingFlags.Public);
            Type routeType = select?.GetParameters()[0].ParameterType;
            if (run == null || select == null || routeType == null)
            {
                Q("ERROR riftrecovery: RiftRunController.SelectRoute not found");
                yield break;
            }
            object recovery = Enum.Parse(routeType, "Recovery");
            bool accepted = select.Invoke(run, new[] { recovery }) is bool result && result;
            Q($"SANCTUARY QA direct_select accepted={(accepted ? 1 : 0)}");
            yield return null;
        }

        IEnumerator RiftElite(string filter)
        {
            foreach (MonoBehaviour unit in FindAll<MonoBehaviour>().Where(x => x != null && x.GetType().Name == "EnemyUnit"))
            {
                Component health = unit.GetComponent("Health");
                if (health == null) continue;
                PropertyInfo dead = health.GetType().GetProperty("IsDead");
                if (dead != null && (bool)dead.GetValue(health, null)) continue;
                PropertyInfo displayName = unit.GetType().GetProperty("DisplayName");
                string title = displayName?.GetValue(unit, null) as string ?? unit.name;
                if (!string.IsNullOrEmpty(filter) && title.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0 &&
                    unit.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                MethodInfo promote = unit.GetType().GetMethod("PromoteToElite", BindingFlags.Instance | BindingFlags.Public);
                if (promote == null) { Q("ERROR riftelite: PromoteToElite not found"); yield break; }
                bool changed = promote.Invoke(unit, null) is bool result && result;
                PropertyInfo maximum = health.GetType().GetProperty("Maximum");
                Q($"RIFT QA elite target={unit.name} title={title} promoted={(changed ? 1 : 0)} hp={maximum?.GetValue(health, null)}");
                yield break;
            }
            Q("ERROR riftelite: no living enemy matches '" + filter + "'");
        }

        IEnumerator RiftGrant(string upgrade)
        {
            MonoBehaviour progression = FindAll<MonoBehaviour>().FirstOrDefault(x => x != null && x.GetType().Name == "HeroProgression");
            if (progression == null) { Q("ERROR riftgrant: HeroProgression not found"); yield break; }
            MethodInfo grant = progression.GetType().GetMethod("GrantUpgrade", BindingFlags.Instance | BindingFlags.Public);
            if (grant == null) { Q("ERROR riftgrant: GrantUpgrade not found"); yield break; }
            Type enumType = grant.GetParameters()[0].ParameterType;
            if (string.IsNullOrEmpty(upgrade) || !Enum.GetNames(enumType).Any(name => string.Equals(name, upgrade, StringComparison.OrdinalIgnoreCase)))
            {
                Q("ERROR riftgrant: expected one of " + string.Join("|", Enum.GetNames(enumType)));
                yield break;
            }
            object id = Enum.Parse(enumType, upgrade, true);
            grant.Invoke(progression, new[] { id });
            Q("RIFT QA granted=" + id);
            yield return null;
        }

        IEnumerator RiftMetaGrant(string amountText)
        {
            if (!int.TryParse(amountText, NumberStyles.Integer, IC, out int amount) || amount <= 0)
            {
                Q("ERROR riftmetagrant: expected a positive integer amount");
                yield break;
            }
            MonoBehaviour progression = FindAll<MonoBehaviour>().FirstOrDefault(x => x != null && x.GetType().Name == "HeroProgression");
            if (progression == null) { Q("ERROR riftmetagrant: HeroProgression not found"); yield break; }
            MethodInfo grant = progression.GetType().GetMethod("GrantMetaExperienceForQa", BindingFlags.Instance | BindingFlags.Public);
            if (grant == null) { Q("ERROR riftmetagrant: GrantMetaExperienceForQa not found"); yield break; }
            grant.Invoke(progression, new object[] { amount });
            Q("RIFT QA meta granted=" + amount);
            yield return null;
        }

        IEnumerator RiftMetaReset()
        {
            MonoBehaviour progression = FindAll<MonoBehaviour>().FirstOrDefault(x => x != null && x.GetType().Name == "HeroProgression");
            if (progression == null) { Q("ERROR riftmetareset: HeroProgression not found"); yield break; }
            MethodInfo reset = progression.GetType().GetMethod("ResetMetaForQa", BindingFlags.Instance | BindingFlags.Public);
            if (reset == null) { Q("ERROR riftmetareset: ResetMetaForQa not found"); yield break; }
            reset.Invoke(progression, null);
            Q("RIFT QA meta reset complete");
            yield return null;
        }

        static string[] Split(string s)
        {
            // words separated by spaces; "..." groups anywhere, '...' when it starts a word (an apostrophe inside a word stays)
            var r = new List<string>(); var cur = new StringBuilder(); char q = '\0';
            foreach (char ch in s)
            {
                if (q != '\0') { if (ch == q) q = '\0'; else cur.Append(ch); continue; }
                if (ch == '"' || (ch == '\'' && cur.Length == 0)) { q = ch; continue; }
                if (char.IsWhiteSpace(ch)) { if (cur.Length > 0) { r.Add(cur.ToString()); cur.Clear(); } continue; }
                cur.Append(ch);
            }
            if (cur.Length > 0) r.Add(cur.ToString());
            return r.ToArray();
        }

        static string Rest(string step, int skipWords, int dropLast)
        {
            var w = Split(step);
            return string.Join(" ", w.Skip(skipWords).Take(Math.Max(0, w.Length - skipWords - dropLast)));
        }

        IEnumerator WaitSec(float s)
        {
            // PNG compression and disk I/O can stretch the real-time clock.
            // Inputs during a fixed-step run use the simulated frame count.
            if (filming || fightFps != 0)
            {
                int count = Mathf.RoundToInt(s * Time.captureFramerate);
                for (int i = 0; i < count; ++i) yield return null;
                yield break;
            }
            float end = Time.unscaledTime + s;
            while (Time.unscaledTime < end) yield return null;
        }
        IEnumerator WaitFrames(int n) { for (int i = 0; i < n; i++) yield return null; }

        IEnumerator WaitLog(string text, float timeout)
        {
            float end = Time.unscaledTime + timeout;
            while (Time.unscaledTime < end)
            {
                lock (recentLogs) if (recentLogs.Any(m => m.Key >= prevStepSeq && m.Value.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)) { Q("SEEN log '" + text + "'"); yield break; }
                yield return null;
            }
            Q("WARN waitlog timed out: '" + text + "'");
        }

        IEnumerator WaitScene(string name, float timeout)
        {
            float end = Time.unscaledTime + timeout;
            while (Time.unscaledTime < end && !string.Equals(SceneManager.GetActiveScene().name, name, StringComparison.OrdinalIgnoreCase)) yield return null;
            Q(string.Equals(SceneManager.GetActiveScene().name, name, StringComparison.OrdinalIgnoreCase) ? "SEEN scene " + name : "WARN waitscene timed out: " + name);
        }

        static readonly Dictionary<string, string> KeyAlias = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "up", "UpArrow" }, { "down", "DownArrow" }, { "left", "LeftArrow" }, { "right", "RightArrow" }, { "shift", "LeftShift" },
            { "ctrl", "LeftCtrl" }, { "control", "LeftCtrl" }, { "alt", "LeftAlt" }, { "esc", "Escape" }, { "return", "Enter" },
            { "spacebar", "Space" }, { "0", "Digit0" }, { "1", "Digit1" }, { "2", "Digit2" }, { "3", "Digit3" }, { "4", "Digit4" },
            { "5", "Digit5" }, { "6", "Digit6" }, { "7", "Digit7" }, { "8", "Digit8" }, { "9", "Digit9" }, { "lshift", "LeftShift" },
            { "rshift", "RightShift" }, { "backspace", "Backspace" }, { "del", "Delete" },
        };

        static Key ParseKey(string s)
        {
            if (KeyAlias.TryGetValue(s, out var a)) s = a;
            if (Enum.TryParse(s, true, out Key k) && k != Key.None) return k;
            throw new ArgumentException("unknown key '" + s + "' (use Input System Key names)");
        }

        static GamepadButton ParsePad(string s)
        {
            if (Enum.TryParse(s, true, out GamepadButton b)) return b;
            throw new ArgumentException("unknown gamepad button '" + s + "'");
        }

        void SetKey(Key k, bool on) { if (on ? keysDown.Add(k) : keysDown.Remove(k)) keysDirty = true; }

        // How the first tracked object moved while a step held input, in its own frame at the start of the step: the
        // plain fact behind "drives backwards" or "steers the wrong way" (Unity: a heading that grows is a turn to the right).
        IEnumerator Moving(IEnumerator inner, string step)
        {
            var t = tracked.Count > 0 ? tracked[0] : null;
            Vector3 p0 = t != null ? t.position : Vector3.zero, f0 = t != null ? t.forward : Vector3.forward;
            float y0 = t != null ? t.eulerAngles.y : 0f;
            string also = string.Join("+", keysDown.Select(k => k.ToString()));
            while (inner.MoveNext()) yield return inner.Current;     // the step itself, frame by frame
            if (t == null) yield break;
            var d = t.position - p0;
            var fwd = new Vector3(f0.x, 0f, f0.z).normalized;
            var right = new Vector3(fwd.z, 0f, -fwd.x);
            float along = Vector3.Dot(d, fwd), side = Vector3.Dot(d, right), turn = Mathf.DeltaAngle(y0, t.eulerAngles.y);
            Q(string.Format(IC, "MOVE {0} during '{1}'{2}: {3:F1} m {4}, {5:F1} m to the {6} of its facing at the start; heading {7:+0;-0;0} deg ({8})",
                t.name, step.Trim(), also.Length > 0 ? " with " + also + " held" : "", Mathf.Abs(along), along < 0 ? "backward" : "forward",
                Mathf.Abs(side), side < 0 ? "left" : "right", turn, Mathf.Abs(turn) < 5f ? "straight" : turn > 0 ? "turned right" : "turned left"));
        }

        IEnumerator PressKeys(Key[] keys, float sec)
        {
            foreach (var k in keys) SetKey(k, true);
            yield return null; yield return null;
            yield return WaitSec(Mathf.Max(0.05f, sec));
            foreach (var k in keys) SetKey(k, false);
            yield return null; yield return null;
        }

        void EnsureMouse()
        {
            if (mouse != null) return;
            mouse = InputSystem.AddDevice<Mouse>("QA Mouse");
            mousePos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            mouseDirty = true;
        }

        void EnsurePad() { if (pad == null) { pad = InputSystem.AddDevice<Gamepad>("QA Gamepad"); padDirty = true; } }

        // X Y from the top-left: fractions when both <= 1, else pixels. Unity screen space has y up.
        static Vector2 ScreenPt(string xs, string ys)
        {
            float x = F(xs), y = F(ys);
            if (x <= 1f && y <= 1f) { x *= Screen.width; y *= Screen.height; }
            return new Vector2(x, Screen.height - y);
        }

        IEnumerator Click(string step, string[] w, bool right)
        {
            EnsureMouse();
            if (w.Length > 1 && w[1].StartsWith("@"))
            {
                string q = Rest(step, 1, 0).Substring(1);
                if (!FindUi(q, out var center, out var what)) { Q("ERROR click: no visible UI element named or labelled '" + q + "'"); yield break; }
                mousePos = center;
                Q(string.Format(IC, "CLICK '{0}' -> {1} at {2:F0},{3:F0} (pixels from the top-left)", q, what, center.x, Screen.height - center.y));
            }
            else mousePos = ScreenPt(w[1], w[2]);
            mouseDirty = true;
            yield return null; yield return null;
            if (right) rmb = true; else lmb = true;
            mouseDirty = true;
            yield return null; yield return null; yield return WaitSec(.06f);
            if (right) rmb = false; else lmb = false;
            mouseDirty = true;
            yield return null; yield return null;
        }

        IEnumerator Look(float dx, float dy, float sec)
        {
            EnsureMouse();
            int frames = Mathf.Max(1, Mathf.RoundToInt(sec / Mathf.Max(0.005f, Time.unscaledDeltaTime)));
            lookPerFrame = new Vector2(dx / frames, dy / frames);
            lookFrames = frames; mouseDirty = true;
            while (lookFrames > 0) yield return null;
            yield return null;
        }

        IEnumerator Stick(string which, float x, float y, float sec)
        {
            EnsurePad();
            var v = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            if (which.StartsWith("r", StringComparison.OrdinalIgnoreCase)) rStick = v; else lStick = v;
            padDirty = true;
            if (sec < 0) { yield return null; yield break; }
            yield return new WaitForSecondsRealtime(sec);
            if (which.StartsWith("r", StringComparison.OrdinalIgnoreCase)) rStick = Vector2.zero; else lStick = Vector2.zero;
            padDirty = true; yield return null;
        }

        IEnumerator Trigger(string which, float v, float sec)
        {
            EnsurePad();
            v = Mathf.Clamp01(v);
            if (which.StartsWith("r", StringComparison.OrdinalIgnoreCase)) rTrig = v; else lTrig = v;
            padDirty = true;
            if (sec < 0) { yield return null; yield break; }
            yield return new WaitForSecondsRealtime(sec);
            if (which.StartsWith("r", StringComparison.OrdinalIgnoreCase)) rTrig = 0; else lTrig = 0;
            padDirty = true; yield return null;
        }

        IEnumerator PadButton(GamepadButton b, float sec)
        {
            EnsurePad();
            padDown.Add(b); padDirty = true;
            yield return null; yield return null;
            yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, sec));
            padDown.Remove(b); padDirty = true;
            yield return null; yield return null;
        }

        // ---------------------------------------------------------------- screenshots
        IEnumerator Shot(string name)
        {
            shotN++;
            string safe = new string(name.Select(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' ? ch : '_').ToArray());
            string path = Path.Combine(outDir, string.Format(IC, "shot_{0:D2}_{1}.png", shotN, safe));
#if QA_HAS_SCREENCAPTURE
            if (Application.isBatchMode) { Q("WARN shot skipped in batch mode: " + path); yield break; }
            yield return new WaitForEndOfFrame();
#if QA_HAS_IMAGECONVERSION
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(path, tex.EncodeToPNG()); }
            finally { Destroy(tex); }
#else
            ScreenCapture.CaptureScreenshot(path);
            float end = Time.unscaledTime + 3f;
            while (!File.Exists(path) && Time.unscaledTime < end) yield return null;
#endif
            Q(string.Format(IC, "SHOT {0} frame={1} scene={2} {3}", path, Time.frameCount, SceneManager.GetActiveScene().name, ShotContext()));
#else
            Q("ERROR shot: the project has no Screen Capture module (Package Manager > Built-in > Screen Capture)");
            yield break;
#endif
        }

        string ShotContext()
        {
            if (tracked.Count == 0 || tracked[0] == null) return "";
            var p = tracked[0].position;
            return string.Format(IC, "{0}={1:F1},{2:F1},{3:F1}", tracked[0].name.Replace(' ', '_'), p.x, p.y, p.z);
        }

        IEnumerator Shots(int n, float interval, string name)
        {
            for (int i = 0; i < n; i++)
            {
                var e = Shot(name + "_" + i);
                while (e.MoveNext()) yield return e.Current;
                if (i < n - 1) yield return new WaitForSecondsRealtime(interval);
            }
        }

        IEnumerator Film(float sec, int fps, string name)
        {
            float previous = Time.captureDeltaTime;
            filming = true;
            try
            {
                // Allow slow PNG writes without skipping the frames between inputs.
                Time.captureFramerate = fps;
                yield return Record(sec, fps, name);
            }
            finally
            {
                Time.captureDeltaTime = previous;
                filming = false;
            }
        }

        IEnumerator Record(float sec, float fps, string name)
        {
#if QA_HAS_SCREENCAPTURE
            if (Application.isBatchMode) { Q("WARN record skipped in batch mode"); yield break; }
            shotN++;
            string safe = new string(name.Select(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' ? ch : '_').ToArray());
            string prefix = Path.Combine(outDir, string.Format(IC, "rec_{0:D2}_{1}_", shotN, safe));
            fps = Mathf.Max(1f, fps);
            int want = Mathf.Max(1, Mathf.RoundToInt(sec * fps)), got = 0;
            float t0 = Time.unscaledTime;
            for (int i = 0; i < want; i++)
            {
                float due = t0 + i / fps;
                while (!filming && Time.unscaledTime < due) yield return null;
                yield return new WaitForEndOfFrame();
#if QA_HAS_IMAGECONVERSION
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                try { File.WriteAllBytes(prefix + i.ToString("D4", IC) + ".png", tex.EncodeToPNG()); got++; }
                finally { Destroy(tex); }
#else
                ScreenCapture.CaptureScreenshot(prefix + i.ToString("D4", IC) + ".png"); got++;
                yield return null;
#endif
            }
            Q(string.Format(IC, "RECORD {0}*.png frames={1} fps={2} seconds={3:F1} captured_fps={4:F1}", prefix, got, fps, got / fps, got / Mathf.Max(0.001f, Time.unscaledTime - t0)));
#else
            Q("ERROR record: the project has no Screen Capture module (Package Manager > Built-in > Screen Capture)");
            yield break;
#endif
        }

        // ---------------------------------------------------------------- audits
        IEnumerator Audit(string[] w)
        {
            string what = w.Length > 1 ? w[1].ToLowerInvariant() : "";
            switch (what)
            {
#if QA_HAS_PHYSICS
                case "colliders": AuditColliders(w.Length > 2 ? F(w[2]) : 250f); return null;
                case "near": AuditNear(ParseV3(w[2]), w.Length > 3 ? F(w[3]) : 4f); return null;
                case "route": AuditRoute(w); return null;
#else
                case "colliders": case "near": case "route": Q("ERROR audit " + what + ": the project has no 3D Physics module"); return null;
#endif
                case "hud": return AuditHudAll(w.Length > 2 ? w[2] : null);
                default: Q("ERROR audit needs colliders | near | route | hud"); return null;
            }
        }

        static Vector3 ParseV3(string s)
        {
            var p = s.Split(',');
            return new Vector3(F(p[0]), F(p[1]), F(p[2]));
        }

        static T[] FindAll<T>() where T : Object
        {
#if UNITY_2022_2_OR_NEWER
#pragma warning disable CS0618 // newer Unity versions deprecate the sort-mode overload; it still works everywhere
            return Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#pragma warning restore CS0618
#else
            return Object.FindObjectsOfType<T>();
#endif
        }

        static string PathOf(Transform t)
        {
            var s = t.name;
            for (var p = t.parent; p != null && s.Length < 90; p = p.parent) s = p.name + "/" + s;
            return s.Replace(' ', '_');
        }

        Vector3 Ref() => tracked.Count > 0 && tracked[0] != null ? tracked[0].position : Vector3.zero;

#if QA_HAS_PHYSICS
        // by name: TerrainCollider and WheelCollider live in optional engine modules (terrain physics, vehicles)
        static bool IsTerrain(Collider c) => c != null && c.GetType().Name == "TerrainCollider";
        static bool IsWheel(Collider c) => c != null && c.GetType().Name == "WheelCollider";

        static bool IsHit(Collider c) => c != null && c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy;

        // Rays toward the centre at a few heights from four sides: does any solid collider that belongs to this
        // renderer's volume stop them?
        bool SolidAt(Bounds b)
        {
            float[] hs = { 0.25f, 0.5f, 0.8f };
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            foreach (var hf in hs)
            {
                float y = Mathf.Min(b.min.y + Mathf.Max(0.5f, b.size.y * hf), b.max.y - 0.05f);
                var c = new Vector3(b.center.x, y, b.center.z);
                foreach (var d in dirs)
                {
                    float ext = Mathf.Abs(Vector3.Dot(b.extents, d)) + 0.5f;
                    var o = c - d * ext;
                    foreach (var h in Physics.RaycastAll(o, d, ext, ~0, QueryTriggerInteraction.Ignore))
                        if (IsHit(h.collider) && !IsTerrain(h.collider) && !IsTracked(h.collider.transform) &&
                            h.collider.bounds.Intersects(b)) return true;
                }
            }
            // floors, roads, ramps: straight down onto the top surface
            for (int k = 0; k < 5; k++)
            {
                var off = k == 0 ? Vector3.zero : new Vector3((k % 2 == 0 ? 0.25f : -0.25f) * b.size.x, 0, (k < 3 ? 0.25f : -0.25f) * b.size.z);
                var top = new Vector3(b.center.x, b.max.y + 0.5f, b.center.z) + off;
                foreach (var h in Physics.RaycastAll(top, Vector3.down, b.size.y + 1f, ~0, QueryTriggerInteraction.Ignore))
                    if (IsHit(h.collider) && !IsTerrain(h.collider) && !IsTracked(h.collider.transform) && h.collider.bounds.Intersects(b)) return true;
            }
            return false;
        }

        void AuditColliders(float maxDist)
        {
            var rf = Ref();
            var see = new List<KeyValuePair<float, string>>();
            int checkedN = 0;
            foreach (var r in FindAll<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || r is SpriteRenderer || r is BillboardRenderer) continue;
                if (IsTracked(r.transform)) continue;
                var b = r.bounds; var sz = b.size;
                if (Mathf.Max(sz.x, sz.z) < 0.4f || sz.y < 0.3f) continue;   // small props, decals, flat planes
                float dist = Vector3.Distance(rf, b.ClosestPoint(rf));
                if (dist > maxDist) continue;
                checkedN++;
                if (!SolidAt(b))
                    see.Add(new KeyValuePair<float, string>(dist, string.Format(IC, "SEE-NOT-HIT {0} dist={1:F0}m size={2:F1}x{3:F1}x{4:F1} at {5:F1},{6:F1},{7:F1}",
                        PathOf(r.transform), dist, sz.x, sz.y, sz.z, b.center.x, b.center.y, b.center.z)));
            }
            var hidden = new List<KeyValuePair<float, string>>();
            var renderers = FindAll<Renderer>().Where(x => x.enabled).Select(x => x.bounds).ToList();
            int neg = 0;
            foreach (var c in FindAll<Collider>())
            {
                if (!IsHit(c) || IsTerrain(c) || c is CharacterController || IsWheel(c) || IsTracked(c.transform)) continue;
                var s = c.transform.lossyScale;
                if (s.x < 0 || s.y < 0 || s.z < 0) { neg++; if (neg <= 10) Q("AUDIT NEGATIVE-SCALE " + PathOf(c.transform) + " scale=" + s.ToString("F2")); }
                var b = c.bounds;
                if (b.size.magnitude < 0.6f) continue;
                if (renderers.Any(rb => rb.Intersects(b))) continue;
                float dist = Vector3.Distance(rf, b.ClosestPoint(rf));
                if (dist > maxDist) continue;
                hidden.Add(new KeyValuePair<float, string>(dist, string.Format(IC, "HIDDEN-BLOCKER {0} {1} dist={2:F0}m size={3:F1}x{4:F1}x{5:F1}",
                    PathOf(c.transform), c.GetType().Name, dist, b.size.x, b.size.y, b.size.z)));
            }
            foreach (var kv in see.OrderBy(k => k.Key).Take(40)) Q("AUDIT " + kv.Value);
            foreach (var kv in hidden.OrderBy(k => k.Key).Take(20)) Q("AUDIT " + kv.Value);
            Q(string.Format(IC, "AUDIT colliders: {0} renderers within {1:F0} m checked, SEE-NOT-HIT={2}, HIDDEN-BLOCKER={3} (boundaries may be intended), NEGATIVE-SCALE={4}",
                checkedN, maxDist, see.Count, hidden.Count, neg));
        }

        string Describe(Collider c)
        {
            var sb = new StringBuilder();
            var b = c.bounds;
            sb.AppendFormat(IC, "{0} {1}{2} layer={3} size={4:F1}x{5:F1}x{6:F1} centre={7:F1},{8:F1},{9:F1}", PathOf(c.transform), c.GetType().Name,
                c.isTrigger ? " trigger" : "", LayerMask.LayerToName(c.gameObject.layer), b.size.x, b.size.y, b.size.z, b.center.x, b.center.y, b.center.z);
            var m = c.sharedMaterial;
            if (m != null) sb.AppendFormat(IC, " material={0} friction={1:F2}/{2:F2} {3} bounce={4:F2}", m.name, m.dynamicFriction, m.staticFriction, m.frictionCombine, m.bounciness);
            else sb.Append(" material=default(friction 0.6)");
            if (c is MeshCollider mc) sb.Append(mc.convex ? " convex" : " concave");
            var rb = c.attachedRigidbody;
            if (rb != null) sb.AppendFormat(IC, " rigidbody={0}{1} mass={2:F0}", rb.name, rb.isKinematic ? " kinematic" : "", rb.mass);
            return sb.ToString();
        }

        void AuditNear(Vector3 p, float r)
        {
            var cols = Physics.OverlapSphere(p, r, ~0, QueryTriggerInteraction.Collide);
            foreach (var c in cols.OrderBy(c => Vector3.Distance(p, c.ClosestPointOnBounds(p))).Take(30))
                Q(string.Format(IC, "AUDIT NEAR {0:F1}m {1}{2}", Vector3.Distance(p, c.ClosestPointOnBounds(p)), IsTracked(c.transform) ? "[tracked] " : "", Describe(c)));
            int bare = 0;
            foreach (var rd in FindAll<Renderer>())
            {
                if (!rd.enabled || rd is ParticleSystemRenderer) continue;
                var b = rd.bounds;
                if ((b.ClosestPoint(p) - p).magnitude > r || b.size.y < 0.3f || IsTracked(rd.transform)) continue;
                if (!SolidAt(b)) { bare++; if (bare <= 10) Q("AUDIT NEAR SEE-NOT-HIT " + PathOf(rd.transform)); }
            }
            Q(string.Format(IC, "AUDIT near {0:F1},{1:F1},{2:F1} r={3}: {4} colliders, {5} drawn objects without collision", p.x, p.y, p.z, r, cols.Length, bare));
        }

        void AuditRoute(string[] w)
        {
            string src = w.Length > 2 ? w[2] : "tel";
            float width = w.Length > 3 && IsNum(w[3]) ? F(w[3]) : 4f;
            float height = w.Length > 4 && IsNum(w[4]) ? F(w[4]) : 1.5f;
            bool loop = w.Any(x => x.Equals("loop", StringComparison.OrdinalIgnoreCase));
            var pts = new List<Vector3>();
            if (src.Equals("tel", StringComparison.OrdinalIgnoreCase)) pts.AddRange(travelled);
            else if (src.StartsWith("pts:", StringComparison.OrdinalIgnoreCase))
                foreach (var s in src.Substring(4).Split('|')) pts.Add(ParseV3(s));
            else
            {
                var go = FindAll<Transform>().FirstOrDefault(t => string.Equals(t.name, src, StringComparison.OrdinalIgnoreCase));
                if (go == null) { Q("ERROR audit route: no active object named " + src); return; }
                var lr = go.GetComponent<LineRenderer>();
                if (lr != null && lr.positionCount > 1)
                {
                    var a = new Vector3[lr.positionCount]; lr.GetPositions(a);
                    pts.AddRange(lr.useWorldSpace ? a : a.Select(x => go.TransformPoint(x)));
                    loop |= lr.loop;
                }
                else foreach (Transform ch in go) pts.Add(ch.position);
            }
            if (pts.Count < 2) { Q("ERROR audit route: fewer than 2 points from " + src); return; }
            int n = loop ? pts.Count : pts.Count - 1;
            var seen = new Dictionary<Collider, string>();
            for (int i = 0; i < n; i++)
            {
                Vector3 a = pts[i], b = pts[(i + 1) % pts.Count];
                var d = b - a; float len = d.magnitude;
                if (len < 0.05f) continue;
                var rot = Quaternion.LookRotation(d / len, Vector3.up);
                var center = (a + b) * 0.5f + Vector3.up * (0.35f + height * 0.5f);   // start 0.35 m above the path: the road is not a blocker
                var half = new Vector3(width * 0.5f, height * 0.5f, len * 0.5f);
                foreach (var c in Physics.OverlapBox(center, half, rot, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!IsHit(c) || IsTracked(c.transform) || seen.ContainsKey(c)) continue;
                    if (c.bounds.max.y < Mathf.Min(a.y, b.y) + 0.35f) continue;   // ground under the path
                    var cp = c.ClosestPointOnBounds((a + b) * 0.5f);
                    var off = Vector3.Cross(d / len, Vector3.up);
                    float side = Vector3.Dot(cp - a, off);
                    seen[c] = string.Format(IC, "BLOCK seg={0} at {1:F1},{2:F1},{3:F1} offset={4:F1}m {5}", i, cp.x, cp.y, cp.z, side, Describe(c));
                }
            }
            foreach (var kv in seen.Take(40)) Q("AUDIT " + kv.Value);
            Q(string.Format(IC, "AUDIT route {0}: {1} points, {2} segments, corridor {3:F1} m wide x {4:F1} m high, BLOCK={5}", src, pts.Count, n, width, height, seen.Count));
        }
#endif

        // ---------------------------------------------------------------- HUD / UI text
        struct UiText { public string who, text; public Rect r; public Transform t; public bool overflow, nofont; public float px; }
        int hudSkipInactive, hudSkipEmpty, hudSkipClear;

        IEnumerator AuditHudAll(string sizes)
        {
            AuditHud("current");
            if (string.IsNullOrEmpty(sizes) || Application.isEditor) yield break;
            int w0 = Screen.width, h0 = Screen.height; var mode = Screen.fullScreenMode;
            foreach (var s in sizes.Split(','))
            {
                var p = s.ToLowerInvariant().Split('x');
                if (p.Length != 2) continue;
                Screen.SetResolution(int.Parse(p[0], IC), int.Parse(p[1], IC), FullScreenMode.Windowed);
                for (int i = 0; i < 6; i++) yield return null;
                AuditHud(Screen.width + "x" + Screen.height);
            }
            Screen.SetResolution(w0, h0, mode);
            for (int i = 0; i < 4; i++) yield return null;
        }

        void AuditHud(string label)
        {
            var items = new List<UiText>();
            hudSkipInactive = hudSkipEmpty = hudSkipClear = 0;
            CollectUgui(items);
#if QA_HAS_UIELEMENTS
            CollectUitk(items);
#endif
            var scr = new Rect(0, 0, Screen.width, Screen.height);
            int bad = 0;
            foreach (var it in items)
            {
                string pos = string.Format(IC, "{0:F0},{1:F0} {2:F0}x{3:F0}", it.r.x, Screen.height - it.r.yMax, it.r.width, it.r.height);
                Q(string.Format(IC, "HUD [{0}] TEXT \"{1}\" at {2} ({3}){4}", label, Clip(it.text, 60), pos, it.who, it.px > 0 ? string.Format(IC, " {0:F0}px", it.px) : ""));
                if (it.r.xMin < scr.xMin - 2 || it.r.yMin < scr.yMin - 2 || it.r.xMax > scr.xMax + 2 || it.r.yMax > scr.yMax + 2) { bad++; Q("HUD [" + label + "] OFFSCREEN \"" + Clip(it.text, 40) + "\" " + pos); }
                if (it.nofont) { bad++; Q("HUD [" + label + "] NOFONT \"" + Clip(it.text, 40) + "\" has no font asset and draws nothing (TextMeshPro: import TMP Essential Resources, QaBuild.ImportTmpEssentials) " + pos); }
                if (it.overflow) { bad++; Q("HUD [" + label + "] OVERFLOW \"" + Clip(it.text, 40) + "\" text does not fit its box " + pos); }
                if (it.px > 0 && it.px * 1080f / Mathf.Max(1, Screen.height) < 13f) { bad++; Q(string.Format(IC, "HUD [{0}] TINY \"{1}\" {2:F0}px (under ~13 px at 1080p)", label, Clip(it.text, 40), it.px)); }
            }
            for (int i = 0; i < items.Count; i++)
                for (int j = i + 1; j < items.Count; j++)
                {
                    var a = items[i]; var b = items[j];
                    if (a.t != null && b.t != null && (a.t.IsChildOf(b.t) || b.t.IsChildOf(a.t))) continue;
                    float ix = Mathf.Min(a.r.xMax, b.r.xMax) - Mathf.Max(a.r.xMin, b.r.xMin), iy = Mathf.Min(a.r.yMax, b.r.yMax) - Mathf.Max(a.r.yMin, b.r.yMin);
                    if (ix <= 0 || iy <= 0) continue;
                    float small = Mathf.Min(a.r.width * a.r.height, b.r.width * b.r.height);
                    if (small > 1 && ix * iy / small > 0.15f) { bad++; Q("HUD [" + label + "] OVERLAP \"" + Clip(a.text, 30) + "\" and \"" + Clip(b.text, 30) + "\""); }
                }
            Q(string.Format(IC, "HUD [{0}] {1} visible texts, {2} problem(s), screen {3}x{4}{5}", label, items.Count, bad, Screen.width, Screen.height,
                hudSkipInactive + hudSkipEmpty + hudSkipClear > 0 ? string.Format(IC, " (not counted: {0} inactive, {1} empty, {2} transparent)", hudSkipInactive, hudSkipEmpty, hudSkipClear) : ""));
        }

        static Type graphicType; static bool graphicLooked;
        static Type GraphicType()
        {
            if (!graphicLooked)
            {
                graphicLooked = true;
                graphicType = Type.GetType("UnityEngine.UI.Graphic, UnityEngine.UI", false);
            }
            return graphicType;
        }

        static bool HasProp(object o, string name)
        {
            try { return o.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public) != null; }
            catch (AmbiguousMatchException) { return true; }
        }

        static object Prop(object o, string name)
        {
            try { return o.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public)?.GetValue(o, null); }
            catch { return null; }   // includes AmbiguousMatchException when a subclass hides the property
        }

        void CollectUgui(List<UiText> items)
        {
            var gt = GraphicType();
            if (gt == null) return;
            var corners = new Vector3[4];
            foreach (var canvas in FindAll<Canvas>())
            {
                if (!canvas.isRootCanvas || !canvas.enabled || canvas.renderMode == RenderMode.WorldSpace) continue;
                var cam = canvas.renderMode == RenderMode.ScreenSpaceCamera ? canvas.worldCamera : null;
                foreach (Component g in canvas.GetComponentsInChildren(gt, false))
                {
                    if (g.GetType().Name.IndexOf("Text", StringComparison.Ordinal) < 0) continue;
                    if (!(g is Behaviour beh) || !beh.isActiveAndEnabled) { hudSkipInactive++; continue; }
                    var text = Prop(g, "text") as string;
                    if (string.IsNullOrWhiteSpace(text)) { hudSkipEmpty++; continue; }
                    if (Prop(g, "color") is Color col && col.a < 0.05f) { hudSkipClear++; continue; }
                    var cg = g.GetComponentInParent<CanvasGroup>();
                    if (cg != null && cg.alpha < 0.05f) { hudSkipClear++; continue; }
                    bool nofont = HasProp(g, "font") && Prop(g, "font") == null;
                    var rt = (RectTransform)g.transform;
                    rt.GetWorldCorners(corners);
                    Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]), c = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
                    var r = Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
                    bool overflow = Prop(g, "isTextOverflowing") is bool ov && ov;
                    float px = 0;
                    var fs = Prop(g, "fontSize");
                    if (fs is float f1) px = f1 * Mathf.Abs(rt.lossyScale.y) * (cam == null ? 1f : Screen.height / Mathf.Max(0.01f, 2f * cam.orthographicSize));
                    else if (fs is int i1) px = i1 * Mathf.Abs(rt.lossyScale.y);
                    if (cam != null && !cam.orthographic) px = 0;   // perspective camera canvas: size not computed
                    items.Add(new UiText { who = g.GetType().Name + " " + PathOf(g.transform), text = text, r = r, t = g.transform, overflow = overflow, nofont = nofont, px = px });
                }
            }
        }

#if QA_HAS_UIELEMENTS
        void CollectUitk(List<UiText> items)
        {
            foreach (var doc in FindAll<UnityEngine.UIElements.UIDocument>())
            {
                if (!doc.isActiveAndEnabled) continue;
                var root = doc.rootVisualElement;
                if (root == null || root.panel == null) continue;
                var panelRect = root.panel.visualTree.worldBound;
                if (panelRect.width < 1 || panelRect.height < 1) continue;
                float sx = Screen.width / panelRect.width, sy = Screen.height / panelRect.height;
                foreach (var l in UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.TextElement>(root).ToList())
                {
                    if (string.IsNullOrWhiteSpace(l.text) || !l.visible || l.resolvedStyle.display == UnityEngine.UIElements.DisplayStyle.None || l.resolvedStyle.opacity < 0.05f) continue;
                    bool hidden = false;
                    for (var p = l.parent; p != null; p = p.parent) if (!p.visible || p.resolvedStyle.display == UnityEngine.UIElements.DisplayStyle.None || p.resolvedStyle.opacity < 0.05f) { hidden = true; break; }
                    if (hidden) continue;
                    var wb = l.worldBound;
                    var r = new Rect(wb.x * sx, Screen.height - (wb.y + wb.height) * sy, wb.width * sx, wb.height * sy);
                    var need = l.MeasureTextSize(l.text, 0, UnityEngine.UIElements.VisualElement.MeasureMode.Undefined, 0, UnityEngine.UIElements.VisualElement.MeasureMode.Undefined);
                    bool wrap = l.resolvedStyle.whiteSpace != UnityEngine.UIElements.WhiteSpace.NoWrap;
                    bool overflow = !wrap && need.x > wb.width + 1.5f;
                    items.Add(new UiText { who = "UITK " + l.GetType().Name + " " + (l.name ?? ""), text = l.text, r = r, t = null, overflow = overflow, px = l.resolvedStyle.fontSize * sy });
                }
            }
        }
#endif

        bool FindUi(string q, out Vector2 center, out string what)
        {
            center = default; what = null;
            var gt = GraphicType();
            var corners = new Vector3[4];
            if (gt != null)
                foreach (var canvas in FindAll<Canvas>())
                {
                    if (!canvas.isRootCanvas || !canvas.enabled || canvas.renderMode == RenderMode.WorldSpace) continue;
                    var cam = canvas.renderMode == RenderMode.ScreenSpaceCamera ? canvas.worldCamera : null;
                    foreach (Component g in canvas.GetComponentsInChildren(gt, false))
                    {
                        if (!(g is Behaviour beh) || !beh.isActiveAndEnabled) continue;
                        var text = Prop(g, "text") as string;
                        bool hit = g.name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 || (text != null && text.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
                        if (!hit) continue;
                        // prefer the clickable parent (a Button around a label)
                        Transform target = g.transform;
                        for (var p = g.transform; p != null; p = p.parent)
                            if (p.GetComponents<Component>().Any(x => x != null && x.GetType().Name is string n && (n == "Button" || n == "Toggle" || n.EndsWith("Button")))) { target = p; break; }
                        ((RectTransform)target).GetWorldCorners(corners);
                        center = RectTransformUtility.WorldToScreenPoint(cam, (corners[0] + corners[2]) * 0.5f);
                        what = "uGUI " + PathOf(target);
                        return true;
                    }
                }
#if QA_HAS_UIELEMENTS
            foreach (var doc in FindAll<UnityEngine.UIElements.UIDocument>())
            {
                var root = doc.isActiveAndEnabled ? doc.rootVisualElement : null;
                if (root == null || root.panel == null) continue;
                var pr = root.panel.visualTree.worldBound;
                foreach (var e in UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.VisualElement>(root).ToList())
                {
                    string text = (e as UnityEngine.UIElements.TextElement)?.text;
                    bool hit = (!string.IsNullOrEmpty(e.name) && e.name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) || (text != null && text.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (!hit || !e.visible || e.resolvedStyle.display == UnityEngine.UIElements.DisplayStyle.None) continue;
                    var wb = e.worldBound;
                    center = new Vector2((wb.x + wb.width / 2) * Screen.width / pr.width, Screen.height - (wb.y + wb.height / 2) * Screen.height / pr.height);
                    what = "UITK " + e.GetType().Name + " " + e.name;
                    return true;
                }
            }
#endif
            return false;
        }
    }
}
#endif
