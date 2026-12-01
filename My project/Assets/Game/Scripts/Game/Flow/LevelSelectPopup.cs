using System.Collections.Generic;
using CardboardCrew.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CardboardCrew.Game
{
    /// <summary>Level Select popup: one cell per level, skinned by progress state (locked / passed / current).</summary>
    public sealed class LevelSelectPopup : MonoBehaviour
    {
        public GameObject Root;
        public RectTransform Grid;
        public Button CellTemplate;
        public Button CloseButton;
        public Sprite Locked, Passed, Current;

        readonly List<GameObject> _cells = new List<GameObject>();
        bool _wired;

        public bool IsOpen => Root != null && Root.activeSelf;

        void Wire()
        {
            if (_wired) return;
            _wired = true;
            if (CloseButton != null) CloseButton.onClick.AddListener(Close);
            if (CellTemplate != null) CellTemplate.gameObject.SetActive(false);
        }

        public void Open()
        {
            Wire();
            Rebuild();
            if (Root != null) Root.SetActive(true);
        }

        public void Close()
        {
            if (Root != null) Root.SetActive(false);
        }

        void Rebuild()
        {
            foreach (var c in _cells)
            {
                if (c == null) continue;
                c.SetActive(false);
                Destroy(c);
            }
            _cells.Clear();
            if (Grid == null || CellTemplate == null) return;

            int highest = SaveService.Progress.HighestUnlockedLevel;
            for (int i = 0; i < GameFlow.LevelCount; i++)
            {
                var b = Instantiate(CellTemplate, Grid);
                b.name = "Level" + (i + 1);
                b.gameObject.SetActive(true);
                _cells.Add(b.gameObject);

                var state = LevelSelect.StateOf(i, highest);
                if (b.image != null) b.image.sprite = state == LevelCellState.Locked ? Locked : state == LevelCellState.Passed ? Passed : Current;
                b.interactable = state != LevelCellState.Locked;
                var label = b.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    label.text = (i + 1).ToString();
                    label.gameObject.SetActive(state != LevelCellState.Locked);
                }
                int index = i;
                b.onClick.AddListener(() =>
                {
                    // Re-check at click time, like the old menu grid.
                    if (LevelSelect.StateOf(index, SaveService.Progress.HighestUnlockedLevel) != LevelCellState.Locked) GameFlow.StartLevel(index);
                });
            }
        }
    }
}
