using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CubeRift
{
    /// <summary>
    /// Archer secondary: a persistent ground telegraph followed by a visual arrow rain
    /// and one deterministic area-damage application.
    /// </summary>
    public sealed class ArrowRainAbility : HeroSecondaryAbility
    {
        private const float AreaRadius = 2.75f;
        private const float GroundHeight = 0.14f;
        private const float WindupDuration = .48f;
        private const float LeadSeconds = .34f;
        private const float MaximumLead = 1.5f;
        private const float VolleyDuration = .36f;
        private const float ImpactHoldDuration = 0.12f;
        private const int ArrowCount = 12;

        private readonly List<ArrowVisual> arrows = new List<ArrowVisual>(ArrowCount);
        private GameObject effectRoot;
        private Transform telegraph;
        private AbilitySigil sigil;

        public override HeroClass AbilityClass => HeroClass.Archer;
        public override string AbilityName => "ARROW RAIN";
        public override float CooldownDuration => 8f;

        protected override IEnumerator CastRoutine()
        {
            CleanupVisuals();

            Vector3 center = SelectImpactPoint();
            effectRoot = new GameObject("ArrowRainAbility_Effect");
            effectRoot.transform.position = center;
            BuildTelegraph();

            try
            {
                float elapsed = 0f;
                while (elapsed < WindupDuration)
                {
                    elapsed += Time.deltaTime;
                    AnimateTelegraph(elapsed, false);
                    yield return null;
                }

                BuildVolley();
                elapsed = 0f;
                while (elapsed < VolleyDuration)
                {
                    elapsed += Time.deltaTime;
                    AnimateTelegraph(WindupDuration + elapsed, false);
                    AnimateVolley(elapsed);
                    yield return null;
                }

                AnimateVolley(VolleyDuration);

                // The only damage event in this ability; arrow visuals never deal damage.
                int hits = DamageEnemiesInRadius(
                    center + Vector3.up * 0.9f,
                    AreaRadius,
                    Owner.AttackDamage * 2.1f);
                Debug.Log($"ARROW RAIN IMPACT: center={center} radius={AreaRadius:0.00} hits={hits}");

                elapsed = 0f;
                while (elapsed < ImpactHoldDuration)
                {
                    elapsed += Time.deltaTime;
                    AnimateTelegraph(WindupDuration + VolleyDuration + elapsed, true);
                    yield return null;
                }
            }
            finally
            {
                CleanupVisuals();
            }
        }

        protected override void OnCancel()
        {
            CleanupVisuals();
        }

        private Vector3 SelectImpactPoint()
        {
            Health target = AimTarget();
            float targetRange = Owner.AttackRange + 4f;
            if (target != null)
            {
                Vector3 toTarget = target.transform.position - Owner.transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude <= targetRange * targetRange)
                {
                    Vector3 targetPoint = target.transform.position;
                    // Predict once when placing the marker. Never drag the damage
                    // area after the telegraph appears or aim through a wall.
                    if (toTarget.sqrMagnitude > AreaRadius * AreaRadius &&
                        target.TryGetComponent<NavMeshAgent>(out var agent) &&
                        agent.isActiveAndEnabled && agent.isOnNavMesh && !agent.isStopped)
                    {
                        Vector3 travel = agent.velocity;
                        travel.y = 0f;
                        Vector3 lead = Vector3.ClampMagnitude(travel * LeadSeconds, MaximumLead);
                        if (lead.sqrMagnitude > .0001f &&
                            (toTarget+lead).sqrMagnitude <= targetRange*targetRange)
                        {
                            Vector3 predicted = targetPoint + lead;
                            targetPoint = agent.Raycast(predicted, out var hit) ? hit.position : predicted;
                            if (RunSaveSystem.IsQaIsolated)
                                Debug.Log($"ARROW RAIN LEAD: target={target.name} metres={Vector3.Distance(target.transform.position,targetPoint):0.00}");
                        }
                    }
                    targetPoint.y = GroundHeight;
                    return targetPoint;
                }
            }

            Vector3 forward = Owner.transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
            Vector3 fallbackPoint = Owner.transform.position + forward * 7f;
            fallbackPoint.y = GroundHeight;
            return fallbackPoint;
        }

        private void BuildTelegraph()
        {
            sigil = AbilitySigil.Create(effectRoot.transform);
            if (sigil != null)
            {
                sigil.Show(HeroClass.Archer, AreaRadius);
                return;
            }
            // Keep the original marker on hardware without the decal shader.
            telegraph = new GameObject("ArrowRain_Telegraph").transform;
            telegraph.SetParent(effectRoot.transform, false);

            const int ringSegments = 48;
            for (int i = 0; i < ringSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / ringSegments;
                Vector3 position = new Vector3(
                    Mathf.Cos(angle) * AreaRadius,
                    0f,
                    Mathf.Sin(angle) * AreaRadius);
                GameObject segment = CreateCube(
                    $"Telegraph_Ring_{i:00}",
                    telegraph,
                    position,
                    new Vector3(i % 4 == 0 ? 0.13f : 0.075f, 0.05f, i % 4 == 0 ? 0.34f : 0.22f));
                segment.transform.localRotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            }

            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI * 2f / 16f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                GameObject spoke = CreateCube(
                    $"Telegraph_Spoke_{i:00}",
                    telegraph,
                    direction * (AreaRadius * 0.72f) + Vector3.up * 0.01f,
                    new Vector3(0.055f, 0.035f, AreaRadius * 0.38f));
                spoke.transform.localRotation = Quaternion.Euler(0f, 90f - angle * Mathf.Rad2Deg, 0f);
            }

            CreateCube("Telegraph_Center_X", telegraph, Vector3.up * 0.02f,
                new Vector3(1.1f, 0.04f, 0.09f)).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            CreateCube("Telegraph_Center_Z", telegraph, Vector3.up * 0.02f,
                new Vector3(1.1f, 0.04f, 0.09f)).transform.localRotation = Quaternion.Euler(0f, -45f, 0f);
        }

        private void AnimateTelegraph(float elapsed, bool impact)
        {
            sigil?.Draw(elapsed / (WindupDuration + VolleyDuration));
            if (telegraph == null) return;
            float pulse = 1f + Mathf.Sin(elapsed * 15f) * 0.025f;
            if (impact) pulse += 0.08f;
            telegraph.localScale = new Vector3(pulse, 1f, pulse);
            telegraph.localRotation = Quaternion.Euler(0f, elapsed * 55f, 0f);
        }

        private void BuildVolley()
        {
            arrows.Clear();
            for (int i = 0; i < ArrowCount; i++)
            {
                float angle = i * 2.39996323f;
                float distance = Mathf.Sqrt((i + 0.5f) / ArrowCount) * AreaRadius * 0.78f;
                Vector3 offset = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                float height = 5.8f + (i % 4) * 0.55f;

                Transform arrow = new GameObject($"ArrowRain_Arrow_{i:00}").transform;
                arrow.SetParent(effectRoot.transform, false);
                arrow.localRotation = Quaternion.Euler(
                    Mathf.Sin(angle) * 7f,
                    angle * Mathf.Rad2Deg,
                    Mathf.Cos(angle) * 7f);

                CreateCube("Shaft", arrow, Vector3.zero, new Vector3(0.075f, 0.78f, 0.075f));
                CreateCube("Head", arrow, Vector3.down * 0.47f, new Vector3(0.18f, 0.2f, 0.18f))
                    .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                CreateCube("Fletching_X", arrow, Vector3.up * 0.34f, new Vector3(0.26f, 0.16f, 0.065f));
                CreateCube("Fletching_Z", arrow, Vector3.up * 0.34f, new Vector3(0.065f, 0.16f, 0.26f));

                arrows.Add(new ArrowVisual
                {
                    Root = arrow,
                    Start = offset + Vector3.up * height,
                    End = offset + Vector3.up * 0.48f,
                    Delay = (i % 4) * 0.035f
                });
            }
            AnimateVolley(0f);
        }

        private void AnimateVolley(float elapsed)
        {
            for (int i = 0; i < arrows.Count; i++)
            {
                ArrowVisual arrow = arrows[i];
                if (arrow.Root == null) continue;
                float duration = Mathf.Max(0.01f, VolleyDuration - arrow.Delay);
                float progress = Mathf.Clamp01((elapsed - arrow.Delay) / duration);
                arrow.Root.localPosition = Vector3.LerpUnclamped(
                    arrow.Start,
                    arrow.End,
                    progress * progress);
            }
        }

        private GameObject CreateCube(
            string objectName,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale)
        {
            GameObject cube = new GameObject(objectName);
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = localScale;
            cube.AddComponent<MeshFilter>().sharedMesh = VoxelGeometry.Cube;
            MeshRenderer renderer = cube.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ClassMaterial;
            renderer.enabled = ClassMaterial != null;
            return cube;
        }

        private void CleanupVisuals()
        {
            arrows.Clear();
            telegraph = null;
            sigil = null;
            if (effectRoot == null) return;
            effectRoot.SetActive(false);
            Destroy(effectRoot);
            effectRoot = null;
        }

        private sealed class ArrowVisual
        {
            public Transform Root;
            public Vector3 Start;
            public Vector3 End;
            public float Delay;
        }
    }
}
