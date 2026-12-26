using UnityEngine;

namespace CubeRift
{
    public sealed class VoxelActorAnimator : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform torso;
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private TrailRenderer weaponTrail;

        private HeroClass heroClass = HeroClass.Warrior;
        private float moveAmount;
        private float moveTarget;
        private float phase;
        private float attackTime = -1f;
        private float windupTime;
        private float windupDuration;
        private float hitTime;
        private float dodgeTime;

        private HeroRig hero;
        private Transform enemyBlade, enemyStaff;
        internal Vector3 Muzzle(Vector3 fallback) => hero == null ? fallback : hero.Muzzle;
        private float duration, contact;
        private bool spinAttack, charging;
        private Vector3 leftHip, rightHip;
        private float clock;
        private float strideSpeed;
        private Vector3 previousForward;
        private float turnLean;

        private void Awake()
        {
            VoxelGeometry.EnhanceActors(visualRoot);
            if (rightArm != null && TryGetComponent<EnemyUnit>(out _))
            {
                enemyBlade = rightArm.Find("OrcCleaver");
                enemyStaff = rightArm.Find("DemonStaff");
                if (enemyStaff != null)
                {
                    enemyStaff.localPosition = new Vector3(0,-.68f,.04f);
                    var shaft = enemyStaff.Find("DemonStaffShaft");
                    if (shaft != null)
                    {
                        shaft.localScale = new Vector3(.14f,1.48f,.14f);
                        shaft.localPosition = Vector3.zero;
                    }
                }
            }
            if (weaponTrail != null) weaponTrail.emitting = false;
            if (leftLeg != null && rightLeg != null && hero == null)
            {
                leftHip = leftLeg.localPosition;
                rightHip = rightLeg.localPosition;
            }
        }

        internal void ConfigureHero(HeroRig rig, HeroClass newClass)
        {
            if (hero == rig) return;
            if (weaponTrail != null) weaponTrail.emitting = false;
            hero = rig;
            visualRoot = rig.Root;
            torso = rig.Spine;
            head = rig.Neck;
            leftArm = rig.Left;
            rightArm = rig.Right;
            leftLeg = visualRoot.Find("LeftLegPivot");
            rightLeg = visualRoot.Find("RightLegPivot");
            leftHip = new Vector3(-.21f,.78f,0);
            rightHip = new Vector3(.21f,.78f,0);
            weaponTrail = rig.Trail;
            heroClass = newClass;
            VoxelGeometry.EnhanceActors(visualRoot);
            ResetPose();
        }

        public void ResetPose()
        {
            attackTime = -1;
            windupTime = dodgeTime = hitTime = moveAmount = moveTarget = strideSpeed = 0;
            if (weaponTrail != null)
            {
                weaponTrail.emitting = false;
                weaponTrail.Clear();
            }
        }

        public void ConfigureClass(HeroClass newClass) => heroClass = newClass;
        public void SetMove(float normalizedSpeed) => moveTarget = Mathf.Clamp01(normalizedSpeed);
        public void TriggerHit() => hitTime = .22f;
        public void TriggerDodge()
        {
            attackTime = -1;
            dodgeTime = .25f;
        }

        public void TriggerWindup(float seconds)
        {
            windupDuration = Mathf.Max(.1f, seconds);
            windupTime = windupDuration;
            attackTime = -1;
        }

        // Enemy brains signal the strike on contact, after their telegraph.
        public void TriggerAttack()
        {
            BeginAction(.39f, .11f, false);
            attackTime = contact;
        }

        public void BeginAction(float seconds, float impact, bool special)
        {
            duration = Mathf.Max(.14f, seconds);
            contact = Mathf.Clamp(impact, .025f, duration - .04f);
            attackTime = 0;
            windupTime = 0;
            spinAttack = special && heroClass == HeroClass.Warrior;
            charging = false;
        }

        public void BeginSecondary(int variant)
        {
            bool first = variant == 0;
            if (heroClass == HeroClass.Warrior)
            {
                BeginAction(.59f, first ? .12f : .35f, false);
                charging = first;
            }
            else if (heroClass == HeroClass.Archer)
                BeginAction(first ? .94f : .52f, first ? .65f : .25f, false);
            else BeginAction(first ? .52f : .88f, first ? .06f : .45f, false);
        }

        private static float Ease(float value) => Mathf.SmoothStep(0f,1f,Mathf.Clamp01(value));

        // Keep the planted boot low and lift the returning foot clear of the ground.
        private void Leg(Transform leg, Vector3 hip, float angle, float lift, float dash)
        {
            leg.localRotation = Quaternion.Euler(angle,0,0);
            float extension = .69f * (1f - Mathf.Cos(angle * Mathf.Deg2Rad));
            leg.localPosition = hip + Vector3.up * (.11f*lift - extension*.65f + .035f*dash);
        }

        private void LateUpdate()
        {
            if (visualRoot == null || leftArm == null || rightArm == null || leftLeg == null || rightLeg == null) return;
            float dt = Time.deltaTime;
            bool title = hero != null && GameFlow.Instance != null && GameFlow.Instance.State == GameState.Title;
            if (title) dt = Time.unscaledDeltaTime;
            clock += dt;
            bool actor = hero != null;
            moveAmount = Mathf.Lerp(moveAmount, moveTarget, 1-Mathf.Exp(-16*dt));
            strideSpeed = Mathf.Lerp(strideSpeed,moveTarget,1-Mathf.Exp(-24*dt));
            phase = Mathf.Repeat(phase + dt * (actor ? 13.4f : 10.8f)*strideSpeed, Mathf.PI*2);
            float m = moveAmount;
            float turn = dt > .0001f && previousForward.sqrMagnitude > .5f
                ? Vector3.SignedAngle(previousForward, transform.forward, Vector3.up) / dt : 0f;
            previousForward = transform.forward;
            turnLean = Mathf.Lerp(turnLean,Mathf.Clamp(turn/280f,-1,1)*m,1-Mathf.Exp(-11*dt));
            float breath = Mathf.Sin(2.6f*clock);
            float stride = Mathf.Sin(phase)*m;
            float lift = Mathf.Cos(phase)*m;
            float sway = Mathf.Cos(phase*2)*m;
            float swing = 37*stride;
            float dash = dodgeTime > 0 ? Mathf.Sin(Mathf.PI * dodgeTime/.25f) : 0;
            float hit = hitTime > 0 ? Mathf.Sin(Mathf.PI * Mathf.Pow(1-hitTime/.22f,.62f)) : 0;
            float yaw = 0, lean = 0, twist = 0, reach = 0, spin = 0, draw = 0, cast = 0;
            float left = -swing*.72f+breath*1.6f-6;
            float right = swing*.69f-breath*1.6f-8;
            float leftOut = -8, rightOut = 8, rightYaw = 0, leftYaw = 0;
            // Keep the tip outside the planted foot during the backswing.
            float wrist = -53 - Mathf.Max(0, right)*.86f, wristYaw = 0;
            bool trail = false;
            float ready = 0, recoil = 0, actionWeight = 0;

            if (actor && heroClass == HeroClass.Archer)
            {
                left = -24f - swing * .38f + breath;
                leftOut = -19f;
            }
            if (enemyBlade != null || enemyStaff != null)
                right = -23f + .32f * swing - breath;
            if (windupTime > 0)
            {
                float p = 1 - windupTime/windupDuration;
                float anticipation = Ease(p/.72f);
                float strike = Ease((p-.81f)/.19f);
                right = Mathf.Lerp(right, -146,anticipation) + 56*strike;
                rightOut = 8 + 22*anticipation;
                left -= 43*anticipation;
                yaw = 32*anticipation - 40*strike;
                lean = -7*anticipation + 15*strike;
                trail = strike > .1f;
                windupTime = Mathf.Max(0,windupTime-dt);
            }

            if (attackTime >= 0)
            {
                attackTime = Mathf.Min(duration,attackTime+dt);
                float p = attackTime/duration;
                float pre = Mathf.Clamp01(attackTime/contact);
                float post = Mathf.Clamp01((attackTime-contact)/(duration-contact));
                float recover = 1-Ease((post-.2f)/.8f);
                float load = Ease(pre)*recover;
                float release = Ease(post/.27f);
                actionWeight = Ease(pre * 1.65f) * recover;
                float weight = Ease(pre*1.65f)*recover;
                if (heroClass == HeroClass.Archer)
                {
                    ready = Ease(pre*2.9f) * recover;
                    draw = Ease((pre-.26f)/.74f) * (1-release);
                    recoil = release;
                    twist = (10f + 44f*(draw + .92f*release))*ready;
                    left = Mathf.Lerp(left,-90+release*16,weight);
                    leftYaw = 10*weight;
                    leftOut -= 12*weight;
                    right = Mathf.Lerp(right, -81+draw*25+release*52,weight);
                    rightYaw = -49*load + release*25*recover;
                    rightOut += 24*release*recover;
                    lean = -5*draw+4*release*recover;
                }
                else if (heroClass == HeroClass.Mage)
                {
                    cast = Ease((pre-.65f)/.35f)*recover;
                    right = Mathf.Lerp(right,-136+58*cast,weight);
                    left = Mathf.Lerp(left,-48-39*cast,weight);
                    leftOut -= 25*load;
                    rightOut += load*17;
                    twist = 19*load-32*cast;
                    lean = -7*load+16*cast;
                    reach = .11f*cast;
                }
                else if (spinAttack)
                {
                    spin = Mathf.Sin(Mathf.PI*p);
                    yaw = -360*Ease((p-.08f)/.86f);
                    right = Mathf.Lerp(right,-68,weight);
                    left = Mathf.Lerp(left,-38,weight);
                    rightOut += 51*weight;
                    leftOut -= 35*weight;
                    wrist = Mathf.Lerp(wrist,-13,weight);
                    wristYaw = 48*weight;
                    lean = 8*spin;
                    trail = p > .16f && p < .8f;
                }
                else if (charging)
                {
                    lean = 22*weight;
                    twist = 22*load;
                    left = Mathf.Lerp(left,-82,weight);
                    right = Mathf.Lerp(right,33,weight);
                    rightOut += 31*load;
                    wrist = Mathf.Lerp(wrist, 39, weight);
                    reach = .21f*load;
                }
                else
                {
                    float strike = Ease((pre-.53f)/.47f);
                    float finish = Ease(post/.29f);
                    float arc = (30 - 40*strike - 25*finish)*weight;
                    yaw = arc;
                    right = Mathf.Lerp(right,-147+55*strike+39*finish,weight);
                    rightYaw = (30-38*strike-27*finish)*weight;
                    rightOut += 21*weight;
                    left = Mathf.Lerp(left,-54+67*strike,weight);
                    leftOut -= 9*weight;
                    wrist = Mathf.Lerp(wrist,-22+21*strike,weight);
                    lean = (-7+17*strike)*weight;
                    reach = .15f*strike*recover;
                    trail = pre > .57f && post < .38f;
                }
                if (p >= 1) attackTime = -1;
            }

            if (weaponTrail != null) weaponTrail.emitting = trail && heroClass == HeroClass.Warrior;
            if (hero?.Sword != null) hero.Sword.localRotation = Quaternion.Euler(wrist,wristYaw,Mathf.Lerp(38,15,actionWeight));
            float bob = -.037f*sway+.015f*m;
            Leg(leftLeg,leftHip,Mathf.Lerp(swing,43,dash),Mathf.Max(0,lift),dash);
            Leg(rightLeg,rightHip,Mathf.Lerp(-swing,-53,dash),Mathf.Max(0,-lift),dash);
            leftArm.localRotation = Quaternion.Euler(Mathf.Lerp(left,30,dash),leftYaw,leftOut-15*dash);
            rightArm.localRotation = Quaternion.Euler(Mathf.Lerp(right,27,dash),rightYaw,rightOut+15*dash);
            if (enemyBlade != null)
            {
                // Keep the guard outside the fist and the point above the floor
                // for both the short cleaver and the scaled Warden greatblade.
                float bend = Mathf.Clamp(-76f - right, -67f, -5f);
                enemyBlade.localRotation = Quaternion.Euler(bend, 0, 17f);
                enemyBlade.localPosition = new Vector3(0,-.68f,.04f) + enemyBlade.localRotation * Vector3.down * .14f;
            }
            if (enemyStaff != null)
            {
                float pitch = 14f + Mathf.Clamp01((-right-32f)/72f)*30f;
                enemyStaff.localRotation = Quaternion.Inverse(rightArm.localRotation) * Quaternion.Euler(pitch,0,-13f);
            }
            float tilt = (actor ? 7*m : 3*m)+lean+27*dash-10*hit;
            if (torso != null)
            {
                torso.localRotation = Quaternion.Euler(tilt,twist+stride*9,2*lift-8*dash+3*hit-7*turnLean);
                if (actor) torso.localPosition = new Vector3(.029f*lift,.82f+.015f*breath-.085f*dash,0);
            }
            if (head != null) head.localRotation = Quaternion.Euler(-tilt*.62f+breath, -twist*.8f-stride*6,0);
            visualRoot.localPosition = new Vector3(0,bob-.052f*dash,reach-.11f*hit);
            visualRoot.localRotation = Quaternion.Euler(0,yaw,-4*dash);
            hero?.Animate(dt,phase,m,dash,draw,cast,spin,ready,recoil,actionWeight);
            hitTime = Mathf.Max(0,hitTime-dt);
            dodgeTime = Mathf.Max(0,dodgeTime-dt);
        }

        private void OnDisable()
        {
            if (weaponTrail != null) weaponTrail.emitting = false;
        }
    }
}
