using System.Collections.Generic;
using System.IO;
using System.Linq;
using Blackbox.Editor.ToolBar.Utils;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements {
    internal sealed class ToolbarGitStatus : BaseToolbarElement {
        private bool _isGitReady;
        private string _rootRepoPath;
        private List<string> _subRepoPaths;
        private string _buttonText;
        private string _buttonTooltip;
        private Texture2D _buttonIcon;

        protected override string Name => "Git Status";
        protected override string Tooltip => "View and switch Git branches. A '*' indicates uncommitted changes.";

        public override void OnInit() {
            _isGitReady = GitUtils.IsGitInstalled;
            RefreshStatus();

            EditorApplication.projectChanged -= OnProjectChanged;
            EditorApplication.projectChanged += OnProjectChanged;
        }

        private void OnProjectChanged() {
            RefreshStatus();
            RequestRefresh();
        }

        private void RefreshStatus() {
            if (!_isGitReady) {
                _buttonText = "Git: N/A";
                _buttonIcon = EditorGUIUtility.IconContent("console.warnicon.sml").image as Texture2D;
                _buttonTooltip = "Git command not found. Is Git installed and in your system's PATH?";
                return;
            }

            var allRepos = GitUtils.FindGitRepositories();
            var projectRoot = Directory.GetParent(Application.dataPath)!.FullName;

            _rootRepoPath = allRepos.Find(p => p == projectRoot);
            _subRepoPaths = allRepos.Where(p => p != projectRoot).ToList();

            int totalRepos = _subRepoPaths.Count + (!string.IsNullOrEmpty(_rootRepoPath) ? 1 : 0);

            if (totalRepos > 0) {
                _buttonText = $" Git: {totalRepos}";
                _buttonIcon = EditorGUIUtility.IconContent("d_CacheServerConnected").image as Texture2D;
                _buttonTooltip = $"{totalRepos} Git repositories found.";
            }
            else {
                _buttonText = "Git: (None)";
                _buttonIcon = EditorGUIUtility.IconContent("d_CacheServerDisconnected").image as Texture2D;
                _buttonTooltip = "No Git repository found in the project.";
            }
        }

        public override IEnumerable<MainToolbarElement> GetDescriptors() {
            yield return new MainToolbarDropdown(
                new MainToolbarContent(_buttonText, _buttonIcon, _buttonTooltip),
                rect => BuildGitMenu().DropDown(rect)) { enabled = _isGitReady };
        }

        private GenericMenu BuildGitMenu() {
            var menu = new GenericMenu();

            if (!_isGitReady) {
                menu.AddDisabledItem(new GUIContent("Git not found on this system"));
                return menu;
            }

            if (!string.IsNullOrEmpty(_rootRepoPath)) {
                var currentBranch = GitUtils.GetCurrentBranch(_rootRepoPath);
                var allBranches = GitUtils.GetLocalBranches(_rootRepoPath);
                var isDirty = GitUtils.HasUncommittedChanges(_rootRepoPath);
                var rootMenuName = $"Unity{(isDirty ? "*" : "")}";

                foreach (var branch in allBranches)
                    menu.AddItem(new GUIContent($"{rootMenuName}/{branch}"), branch == currentBranch,
                        () => GitUtils.SwitchBranch(_rootRepoPath, branch));
            }

            if (_subRepoPaths.Any()) {
                if (!string.IsNullOrEmpty(_rootRepoPath)) menu.AddSeparator("");

                foreach (var repoPath in _subRepoPaths) {
                    var repoName = Path.GetFileName(repoPath);
                    var currentBranch = GitUtils.GetCurrentBranch(repoPath);
                    var allBranches = GitUtils.GetLocalBranches(repoPath);
                    var isDirty = GitUtils.HasUncommittedChanges(repoPath);

                    if (!allBranches.Any()) continue;

                    var repoMenuName = $"{repoName}{(isDirty ? "*" : "")}";

                    foreach (var branch in allBranches)
                        menu.AddItem(new GUIContent($"{repoMenuName}/{branch}"), branch == currentBranch,
                            () => GitUtils.SwitchBranch(repoPath, branch));
                }
            }

            if (menu.GetItemCount() == 0)
                menu.AddDisabledItem(new GUIContent("No Git repository found"));

            return menu;
        }
    }
}