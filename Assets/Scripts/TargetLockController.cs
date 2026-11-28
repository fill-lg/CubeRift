using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CubeRift
{
    public sealed class TargetLockController : MonoBehaviour
    {
        [SerializeField, Min(2f)] private float selectionRange = 18f;
        private readonly List<Health> enemies = new List<Health>();
        private readonly HashSet<Health> visited = new HashSet<Health>();
        private InputAction cycleAction;
        private InputAction toggleAction;

        public Health Current { get; private set; }

        private void Awake()
        {
            cycleAction = new InputAction("CycleTarget", InputActionType.Button);
            cycleAction.AddBinding("<Keyboard>/q");
            toggleAction = new InputAction("ToggleTarget", InputActionType.Button);
            toggleAction.AddBinding("<Mouse>/middleButton");
        }

        private void OnEnable()
        {
            cycleAction.Enable();
            toggleAction.Enable();
        }

        private void OnDisable()
        {
            cycleAction.Disable();
            toggleAction.Disable();
        }

        private void Start() => RefreshEnemies();

        private void Update()
        {
            if (Current != null && !IsEligible(Current)) ClearTarget();
            if (GameFlow.Instance == null || GameFlow.Instance.State != GameState.Playing) return;

            if (toggleAction.WasPressedThisFrame()) ToggleNearest();
            if (cycleAction.WasPressedThisFrame()) CycleTarget();
        }

        public void RefreshEnemies()
        {
            ClearTarget();
            visited.Clear();
            enemies.Clear();
            Health playerHealth = GetComponent<Health>();
            foreach (Health candidate in FindObjectsByType<Health>(FindObjectsSortMode.None))
            {
                if (candidate != playerHealth && candidate.GetComponent<EnemyUnit>() != null)
                    enemies.Add(candidate);
            }
        }

        private bool IsEligible(Health target)
        {
            if (target == null || target.IsDead) return false;
            Vector3 offset = target.transform.position - transform.position;
            offset.y = 0f;
            return offset.sqrMagnitude <= selectionRange * selectionRange;
        }

        public Health NearestAvailableTarget() => NearestAvailable();

        private Health NearestAvailable()
        {
            return enemies.Where(IsEligible)
                .OrderBy(target => (target.transform.position - transform.position).sqrMagnitude)
                .FirstOrDefault();
        }

        private void ToggleNearest()
        {
            visited.Clear();
            if (Current != null)
            {
                ClearTarget();
                return;
            }
            Select(NearestAvailable());
        }

        private void CycleTarget()
        {
            List<Health> unvisited = enemies.Where(target => IsEligible(target) && !visited.Contains(target))
                .OrderBy(target => (target.transform.position - transform.position).sqrMagnitude)
                .ToList();
            if (unvisited.Count == 0)
            {
                visited.Clear();
                ClearTarget();
                return;
            }
            Select(unvisited[0]);
        }

        private void Select(Health target)
        {
            Current = target;
            if (Current == null) return;
            visited.Add(Current);
            Debug.Log($"TARGET LOCK: {Current.name}");
        }

        public void ClearTarget()
        {
            if (Current != null) Debug.Log("TARGET LOCK: cleared");
            Current = null;
        }

        public string QaTel() =>
            $"target={(Current == null ? "None" : Current.name)} available={enemies.Count(IsEligible)}";
    }
}
