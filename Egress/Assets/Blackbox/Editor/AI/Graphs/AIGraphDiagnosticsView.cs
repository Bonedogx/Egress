using System;
using System.Collections.Generic;
using System.Linq;
using Blackbox.Runtime.AI.Graphs;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blackbox.Editor.AI.Graphs {
    public sealed class AIGraphDiagnosticsView : VisualElement {
        private readonly Action<string> onIssueSelected;

        private readonly Label summaryLabel;
        private readonly ScrollView issueList;

        public AIGraphDiagnosticsView(Action<string> onIssueSelected) {
            this.onIssueSelected = onIssueSelected;

            style.height = 160;
            style.minHeight = 110;
            style.flexShrink = 0;

            style.paddingLeft = 10;
            style.paddingRight = 10;
            style.paddingTop = 6;
            style.paddingBottom = 6;

            style.borderTopWidth = 1;
            style.borderTopColor =
                new Color(0.25f, 0.25f, 0.25f, 1f);

            VisualElement header = new();

            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.marginBottom = 6;

            Label title = new("Diagnostics");

            title.style.unityFontStyleAndWeight =
                FontStyle.Bold;

            summaryLabel = new Label("No issues");

            summaryLabel.style.marginLeft = 12;
            summaryLabel.style.color =
                new Color(0.65f, 0.65f, 0.65f);

            header.Add(title);
            header.Add(summaryLabel);

            issueList = new ScrollView(
                ScrollViewMode.Vertical);

            issueList.style.flexGrow = 1;

            Add(header);
            Add(issueList);
        }

        public void SetIssues(
            IReadOnlyList<AIGraphValidationIssue> issues) {
            issueList.Clear();

            if (issues == null || issues.Count == 0) {
                summaryLabel.text = "No issues";

                issueList.Add(new Label(
                    "Graph validation passed."));

                return;
            }

            int errors = issues.Count(issue =>
                issue.Severity == AIGraphValidationSeverity.Error);

            int warnings = issues.Count(issue =>
                issue.Severity == AIGraphValidationSeverity.Warning);

            int infos = issues.Count(issue =>
                issue.Severity == AIGraphValidationSeverity.Info);

            summaryLabel.text =
                $"{errors} Errors  |  {warnings} Warnings  |  {infos} Info";

            var orderedIssues = issues
                .OrderBy(issue => GetSeverityOrder(issue.Severity))
                .ToList();

            foreach (AIGraphValidationIssue issue in orderedIssues) {
                AddIssue(issue);
            }
        }

        private void AddIssue(AIGraphValidationIssue issue) {
            string severity = issue.Severity switch {
                AIGraphValidationSeverity.Error => "ERROR",
                AIGraphValidationSeverity.Warning => "WARNING",
                _ => "INFO"
            };

            string text = $"[{severity}] {issue.Message}";

            if (string.IsNullOrEmpty(issue.NodeId)) {
                Label label = new(text);
                label.style.marginBottom = 4;

                issueList.Add(label);
                return;
            }

            Button button = new(() => { onIssueSelected?.Invoke(issue.NodeId); }) {
                text = text,
                tooltip = "Select the node associated with this issue."
            };

            button.style.marginBottom = 3;
            button.style.unityTextAlign = TextAnchor.MiddleLeft;

            issueList.Add(button);
        }

        private static int GetSeverityOrder(
            AIGraphValidationSeverity severity) {
            return severity switch {
                AIGraphValidationSeverity.Error => 0,
                AIGraphValidationSeverity.Warning => 1,
                _ => 2
            };
        }
    }
}