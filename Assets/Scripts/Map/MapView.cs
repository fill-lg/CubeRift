using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CubeRift
{
    /// <summary>
    /// Minimal location map UI. Shows all nodes of the current location graph, connections
    /// between them, the player's current position, and unlocked/visited states. The player
    /// selects a node to travel to; confirmation triggers a room transition.
    /// </summary>
    public sealed class MapView : MonoBehaviour
    {
        [SerializeField] private GameObject mapPanel;
        [SerializeField] private GameObject nodePrefab;
        [SerializeField] private GameObject connectionPrefab;
        [SerializeField] private TMP_Text mapTitle;
        [SerializeField] private TMP_Text mapHint;
        [SerializeField] private Transform nodeContainer;
        [SerializeField] private Transform connectionContainer;

        private LocationMapGraph graph;
        private Action<string> onNodeSelected;
        private readonly Dictionary<string, GameObject> nodeViews = new Dictionary<string, GameObject>();
        private readonly List<GameObject> connectionViews = new List<GameObject>();
        private string selectedNodeId;

        public void Configure(LocationMapGraph graph, Action<string> onNodeSelected)
        {
            this.graph = graph;
            this.onNodeSelected = onNodeSelected;
            selectedNodeId = graph.StartNode.Id;
            Rebuild();
        }

        public void Show(string title, string hint)
        {
            if (mapPanel != null) mapPanel.SetActive(true);
            if (mapTitle != null) mapTitle.text = title;
            if (mapHint != null) mapHint.text = hint;
            Rebuild();
        }

        public void Hide()
        {
            if (mapPanel != null) mapPanel.SetActive(false);
        }

        public bool IsVisible => mapPanel != null && mapPanel.activeSelf;

        public string QaTel() =>
            $"map_visible={(IsVisible ? 1 : 0)} map_selected={selectedNodeId ?? "None"} map_nodes={(graph != null ? graph.NodeCount : 0)}";

        private void Update()
        {
            if (!IsVisible || graph == null) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Hide();
                onNodeSelected?.Invoke(null);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            {
                onNodeSelected?.Invoke(selectedNodeId);
            }
        }

        private void Rebuild()
        {
            ClearViews();
            if (graph == null || nodeContainer == null) return;

            // Draw connections first (behind nodes).
            foreach (LocationMapNode node in graph.Nodes)
            {
                foreach (string targetId in node.Connections)
                {
                    if (graph.GetNode(targetId) == null) continue;
                    DrawConnection(node, graph.GetNode(targetId));
                }
            }

            // Draw nodes.
            foreach (LocationMapNode node in graph.Nodes)
            {
                GameObject nodeView = CreateNodeView(node);
                nodeViews[node.Id] = nodeView;
            }

            UpdateSelection();
        }

        private void ClearViews()
        {
            foreach (GameObject view in connectionViews)
                if (view != null) Destroy(view);
            connectionViews.Clear();
            foreach (GameObject view in nodeViews.Values)
                if (view != null) Destroy(view);
            nodeViews.Clear();
        }

        private void DrawConnection(LocationMapNode from, LocationMapNode to)
        {
            if (connectionPrefab == null || connectionContainer == null) return;
            GameObject line = Instantiate(connectionPrefab, connectionContainer);
            var rect = line.GetComponent<RectTransform>();
            if (rect == null) return;

            Vector2 fromPos = from.Position;
            Vector2 toPos = to.Position;
            Vector2 direction = (toPos - fromPos).normalized;
            float distance = Vector2.Distance(fromPos, toPos);
            rect.anchoredPosition = (fromPos + toPos) * 0.5f;
            rect.sizeDelta = new Vector2(distance, 3f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

            var image = line.GetComponent<Image>();
            if (image != null)
                image.color = to.Unlocked ? new Color(0.35f, 0.85f, 1f, 0.6f) : new Color(0.2f, 0.2f, 0.25f, 0.4f);
            connectionViews.Add(line);
        }

        private GameObject CreateNodeView(LocationMapNode node)
        {
            if (nodePrefab == null || nodeContainer == null) return null;
            GameObject view = Instantiate(nodePrefab, nodeContainer);
            var rect = view.GetComponent<RectTransform>();
            if (rect == null) return view;
            rect.anchoredPosition = node.Position;

            var button = view.GetComponent<Button>();
            if (button != null)
            {
                string nodeId = node.Id;
                button.onClick.AddListener(() => SelectNode(nodeId));
            }

            var text = view.GetComponentInChildren<TMP_Text>();
            if (text != null)
                text.text = node.Title;

            var image = view.GetComponent<Image>();
            if (image != null)
            {
                if (node.IsCurrent)
                    image.color = new Color(1f, 0.8f, 0.3f, 1f);
                else if (node.Visited)
                    image.color = new Color(0.5f, 0.5f, 0.5f, 1f);
                else if (node.Unlocked)
                    image.color = new Color(0.35f, 0.85f, 1f, 1f);
                else
                    image.color = new Color(0.2f, 0.2f, 0.25f, 1f);
            }

            return view;
        }

        private void SelectNode(string nodeId)
        {
            if (graph == null) return;
            var node = graph.GetNode(nodeId);
            if (node == null || !node.Unlocked || node.Id == selectedNodeId) return;
            selectedNodeId = nodeId;
            UpdateSelection();
        }

        private void UpdateSelection()
        {
            if (graph == null) return;
            foreach (var kv in nodeViews)
            {
                var node = graph.GetNode(kv.Key);
                bool isSelected = kv.Key == selectedNodeId;
                bool isCurrent = node != null && node.IsCurrent;
                var image = kv.Value.GetComponent<Image>();
                if (image != null)
                {
                    if (isSelected)
                        image.color = Color.yellow;
                    else if (isCurrent)
                        image.color = new Color(1f, 0.8f, 0.3f, 1f);
                    else if (node != null && node.Visited)
                        image.color = new Color(0.5f, 0.5f, 0.5f, 1f);
                    else if (node != null && node.Unlocked)
                        image.color = new Color(0.35f, 0.85f, 1f, 1f);
                    else
                        image.color = new Color(0.2f, 0.2f, 0.25f, 1f);
                }
            }
        }
    }
}
