using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Minecraft.Mission.Save
{
    /// <summary>
    /// Resume menu for scene MissionSlice. Lists all 20 quit moments by resume_case_id
    /// (RC-01..RC-20). Picking one and pressing Continue jumps the mission to THAT
    /// moment. It never loads "the latest save" and never starts from the beginning.
    /// Escape shows or hides the menu.
    /// </summary>
    public sealed class ResumeMenu : MonoBehaviour
    {
        [SerializeField] private MissionStateMachine mission;

        private Vector2 _scroll;
        private bool _visible = true;

        public IReadOnlyList<ResumeCase> Entries => ResumeCase.All;
        public ResumeCase Selected { get; private set; }
        public string Status { get; private set; } = "";

        /// <summary>For tests and bootstrap code that create the menu at runtime.</summary>
        public void Init(MissionStateMachine target) { mission = target; }

        public void Select(string id)
        {
            Selected = ResumeCase.All.FirstOrDefault(c => c.Id == id);
            Status = Selected == null ? $"Unknown quit moment '{id}'." : "";
        }

        /// <summary>Returns true if the mission was resumed at the selected moment.</summary>
        public bool Continue()
        {
            if (Selected == null)
            {
                Status = "Pick a quit moment first.";
                return false;
            }

            try
            {
                MissionSaveData data = ResumeCase.BuildSaveData(Selected);
                MissionSaveMapper.Apply(mission, data);
                Status = $"Resumed at {Selected.Id}.";
                _visible = false;
                return true;
            }
            catch (InvalidOperationException e)
            {
                Status = e.Message;      // for example: SRP coordinates not filled in
                Debug.LogError(e.Message);
                return false;
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) _visible = !_visible;
        }

        private void OnGUI()
        {
            if (!_visible) return;

            GUILayout.BeginArea(new Rect(20, 20, Screen.width - 40, Screen.height - 40), GUI.skin.box);
            GUILayout.Label("Resume mission: pick a quit moment (" + Entries.Count + ")");

            _scroll = GUILayout.BeginScrollView(_scroll);
            Color previous = GUI.backgroundColor;
            foreach (ResumeCase c in Entries)
            {
                GUI.backgroundColor = c == Selected ? Color.green : previous;
                if (GUILayout.Button($"{c.Id}   [{c.Zone}]   {c.Beat}", GUILayout.Height(28)))
                {
                    Select(c.Id);
                }
            }
            GUI.backgroundColor = previous;
            GUILayout.EndScrollView();

            GUI.enabled = Selected != null;
            if (GUILayout.Button("Continue", GUILayout.Height(40))) Continue();
            GUI.enabled = true;

            if (!string.IsNullOrEmpty(Status)) GUILayout.Label(Status);
            GUILayout.EndArea();
        }
    }
}
