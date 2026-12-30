using System.Collections.Generic;
using UnityEngine;

namespace CubeRift
{
    // One room owns both the warnings and their hit tests. No colliders or navigation changes.
    internal sealed class RiftFracture : MonoBehaviour
    {
        private const float Windup = 1.65f;
        private const float Afterglow = .72f;
        private const float HalfWidth = 1.55f;
        private enum Shape { Mark, Along, Across, Cross }
        private enum Phase { Waiting, Warning, Strike }
        private GameFlow flow;
        private IReadOnlyList<Health> enemies;
        private int tier, width, wave;
        private Phase phase;
        private Shape shape;
        private float clock;
        private readonly Strip[] strips = new Strip[2];
        private Vector3 center;
        private RiftShardMesh fx;
        private ActorCue[] actors;
        private float timeInRoom;

        internal void Initialize(GameFlow owner, int level, int roomWidth, IReadOnlyList<Health> targets,
            Material edge, Material hot, RiftShardMesh effects)
        {
            flow = owner;
            enemies = targets;
            tier = level;
            width = roomWidth;
            fx = effects;
            if (fx != null && (tier == 1 || tier == 2 || tier == 5))
            {
                actors = new ActorCue[targets.Count];
                for (int i=0;i<targets.Count;++i) actors[i] = new ActorCue(targets[i],tier==1);
            }
            if (tier < 3) return;
            clock = 2.45f;
            strips[0] = new Strip(transform, edge, hot);
            if (tier == 5) strips[1] = new Strip(transform, edge, hot);
        }

        private void Update()
        {
            if (flow == null || flow.State == GameState.Paused || flow.State == GameState.Map) return;
            if (!flow.RiskActive || (flow.EnemiesRemaining == 0 && phase != Phase.Strike) || flow.PlayerHealth.IsDead)
            {
                gameObject.SetActive(false);
                return;
            }
            timeInRoom += Time.deltaTime;
            if (tier < 3) return;
            clock -= Time.deltaTime;
            if (phase == Phase.Warning)
            {
                float t = Mathf.Clamp01(1f - clock / Windup);
                foreach (var strip in strips) strip?.Animate(t);
            }
            if (clock > 0) return;
            switch (phase)
            {
                case Phase.Waiting:
                    Warn(flow.PlayerHealth.transform.position);
                    phase = Phase.Warning;
                    clock = Windup;
                    break;
                case Phase.Warning:
                    Strike();
                    phase = Phase.Strike;
                    clock = Afterglow;
                    break;
                default:
                    foreach (var strip in strips) strip?.Hide();
                    phase = Phase.Waiting;
                    clock = (tier == 5 ? 2.58f : 3.18f) - Afterglow;
                    break;
            }
        }

        private void Warn(Vector3 at)
        {
            // Lock the footprint once. Neither mouse aim nor later movement drags it after the hero.
            shape = tier == 3 ? Shape.Mark :
                tier == 4 ? (wave % 2 == 0 ? Shape.Along : Shape.Across) :
                (wave % 2 == 0 ? Shape.Cross : Shape.Mark);
            wave++;
            float x = Mathf.Clamp(at.x, -width*.5f+HalfWidth, width*.5f-HalfWidth);
            float z = Mathf.Clamp(at.z, -12.5f+HalfWidth, 12.5f-HalfWidth);
            center = new Vector3(x,0,z);
            float size = HalfWidth*2f;
            if (shape == Shape.Mark) strips[0].Show(x,z,size,size);
            else if (shape == Shape.Across) strips[0].Show(0,z,width,size);
            else strips[0].Show(x,0,size,25);
            if (shape == Shape.Cross) strips[1].Show(0,z,width,size);
            if (RunSaveSystem.IsQaIsolated)
                Debug.Log($"FRACTURE warn tier={tier} shape={shape} x={x:0.00} z={z:0.00} delay={Windup:0.00}");
        }

        private bool Covers(Health target) => target != null && !target.IsDead &&
            (strips[0].Contains(target.transform.position) || (strips[1]?.Contains(target.transform.position) ?? false));

        private void Strike()
        {
            // Resolve the union once, including at the intersection. Enemies can be lured into it.
            int damage = 6 + 2*tier;
            bool caught = Covers(flow.PlayerHealth);
            if (caught) flow.PlayerHealth.TakeEnemyDamage(damage);
            int victims = 0;
            if (!flow.PlayerHealth.IsDead)
                foreach (Health enemy in enemies)
                    if (Covers(enemy))
                    {
                        enemy.TakeDamage(damage*1.5f);
                        victims++;
                    }
            if (RunSaveSystem.IsQaIsolated)
                Debug.Log($"FRACTURE strike shape={shape} inside={caught} enemies={victims} damage={damage}");
        }

        private void LateUpdate()
        {
            if (fx == null || flow == null || flow.State != GameState.Playing || Time.deltaTime <= 0f) return;
            fx.Begin();
            if (actors != null)
                foreach (var actor in actors) actor.Draw(fx,Time.deltaTime,timeInRoom);
            if (phase == Phase.Warning)
                fx.Charge(center,1f-clock/Windup,shape==Shape.Mark,shape==Shape.Cross);
            else if (phase == Phase.Strike)
            {
                float t = Mathf.Clamp01(1f-clock/Afterglow);
                if (t > .16f) foreach (var strip in strips) strip?.Hide();
                if (shape == Shape.Mark || shape == Shape.Cross) fx.Burst(center,t,shape==Shape.Cross);
                if (shape == Shape.Along || shape == Shape.Cross)
                    fx.Teeth(new Vector3(center.x,0,0),true,25,center.z,t,false);
                if (shape == Shape.Across || shape == Shape.Cross)
                    fx.Teeth(new Vector3(0,0,center.z),false,width,center.x,t,shape==Shape.Cross);
            }
            fx.Submit();
        }

        // Observe the existing windup and shield. Effects never schedule a second attack.
        private sealed class ActorCue
        {
            private readonly Health target;
            private readonly Transform indicator;
            private readonly bool surge;
            private readonly DemonBrain caster;
            private bool active;
            private float timer = 1f;
            private Vector3 position, forward;

            internal ActorCue(Health enemy, bool attacks)
            {
                target = enemy;
                surge = attacks;
                if (surge)
                {
                    indicator = enemy.transform.Find("AttackWarning");
                    if (enemy.GetComponent<EnemyUnit>().Archetype == EnemyArchetype.DemonCaster)
                        caster = enemy.GetComponent<DemonBrain>();
                }
                else active = enemy.CurrentShield > 0;
            }

            internal void Draw(RiftShardMesh mesh, float dt, float age)
            {
                bool live = target != null && !target.IsDead;
                bool preparing = caster != null ? caster.PreparingVolley : indicator != null && indicator.gameObject.activeInHierarchy;
                bool next = live && (surge ? preparing : target.CurrentShield > 0);
                if (next)
                {
                    if (!active) timer = 0;
                    position = target.transform.position;
                    forward = target.transform.forward;
                    if (surge) mesh.Surge(position,forward,timer,false,caster != null);
                    else if (age < .64f) mesh.Guard(position,age/.64f,false);
                }
                else
                {
                    if (active) timer = 0;
                    if (surge && live && timer < .28f) mesh.Surge(position,forward,timer/.28f,true,caster != null);
                    if (!surge && timer < .5f) mesh.Guard(position+Vector3.up*.45f,timer/.5f,true);
                }
                if (active != next && RunSaveSystem.IsQaIsolated)
                    Debug.Log($"FRACTURE cue type={(surge ? "Surge" : "Guard")} live={live} charging={next} at={age:0.00}");
                active = next;
                timer += dt;
            }
        }

        private sealed class Strip
        {
            private readonly Transform root;
            private readonly Transform[] rim = new Transform[4], countdown = new Transform[2];
            private readonly Transform[] ticks = new Transform[15];
            private Vector2 center, half;
            private bool along;
            internal Strip(Transform parent, Material edge, Material hot)
            {
                root = RiftMarket.Joint(parent,"Fissure",Vector3.zero);
                for (int i=0; i<rim.Length; ++i) rim[i] = Bar("Limit",edge);
                for (int i=0; i<countdown.Length; ++i) countdown[i] = Bar("Countdown",hot);
                for (int i=0; i<ticks.Length; ++i) ticks[i] = Bar("Crack",edge);
                Hide();
            }

            private Transform Bar(string name, Material material)
            {
                var bar = RiftMarket.Part(root,name,Vector3.zero,Vector3.one,material);
                bar.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return bar;
            }
            internal void Show(float x, float z, float w, float d)
            {
                center = new Vector2(x,z);
                half = new Vector2(w,d)*.5f;
                along = d >= w;
                root.localPosition = new Vector3(x,along ? .094f : .103f,z);
                root.localRotation = Quaternion.Euler(0,along ? 0f : 90f,0);
                root.gameObject.SetActive(true);
                float length = Mathf.Max(w,d);
                for (int side=0; side<2; ++side)
                {
                    float sign = 2*side-1;
                    rim[side].localPosition = Vector3.right*(HalfWidth*sign);
                    rim[side].localScale = new Vector3(.085f,.036f,length);
                    rim[side+2].localPosition = Vector3.forward*(length*.5f*sign);
                    rim[side+2].localScale = new Vector3(2*HalfWidth,.042f,.085f);
                }
                int count = length < 4f ? 5 : ticks.Length;
                for (int i=0; i<ticks.Length; ++i)
                {
                    ticks[i].gameObject.SetActive(i<count);
                    if (i>=count) continue;
                    ticks[i].localPosition = new Vector3(0,0,length*((i+.5f)/count-.5f));
                    ticks[i].localRotation = Quaternion.Euler(0,i%2==0?25:-25,0);
                    ticks[i].localScale = new Vector3(.48f,.035f,.09f);
                }
                Animate(0);
            }

            internal void Animate(float t)
            {
                if (!root.gameObject.activeSelf) return;
                float length = Mathf.Max(half.x,half.y)*2f;
                for (int i=0; i<2; ++i)
                {
                    float sign = 2*i-1;
                    bool erupt = t >= 1f;
                    countdown[i].localPosition = new Vector3(sign*(erupt ? .08f : (1f-t)*1.39f),.03f,0);
                    countdown[i].localScale = new Vector3(erupt ? .11f : .045f+.05f*t,erupt ? .072f : .035f,length);
                }
            }

            internal void Hide() => root.gameObject.SetActive(false);
            internal bool Contains(Vector3 p) => root.gameObject.activeSelf &&
                Mathf.Abs(p.x-center.x)<=half.x && Mathf.Abs(p.z-center.y)<=half.y;
        }
    }
}
