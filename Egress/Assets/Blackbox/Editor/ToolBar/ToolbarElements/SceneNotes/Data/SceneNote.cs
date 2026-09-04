using System;
using System.Collections.Generic;
using UnityEngine;

namespace Blackbox.Editor.ToolBar.ToolbarElements.SceneNotes.Data {
    /// <summary>
    /// Classifies the intent of a <see cref="SceneNote"/> so it can be color-coded and filtered.
    /// </summary>
    public enum SceneNoteType {
        Note, Task, Issue
    }

    /// <summary>
    /// A single annotation pinned to a world-space position in a scene.
    /// </summary>
    [Serializable]
    public class SceneNote {
        public string id;
        public string text;
        public Vector3 position;
        public SceneNoteType noteType;
        public bool isResolved;
        public string author;
        public string createdDate;

        public SceneNote(Vector3 position, string text, SceneNoteType noteType) {
            id = Guid.NewGuid().ToString();
            this.position = position;
            this.text = text;
            this.noteType = noteType;
            isResolved = false;
            author = Environment.UserName;
            createdDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        }
    }

    /// <summary>
    /// All <see cref="SceneNote"/>s belonging to a single scene, keyed by that scene's asset GUID.
    /// </summary>
    [Serializable]
    public class SceneNoteData {
        public string sceneGuid;
        public List<SceneNote> notes = new();

        public SceneNoteData(string sceneGuid) {
            this.sceneGuid = sceneGuid;
        }
    }
}
