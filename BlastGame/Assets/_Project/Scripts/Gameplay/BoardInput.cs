using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BlastGame.Gameplay
{
    /// <summary>Turns screen taps/clicks into board cells.</summary>
    public class BoardInput : MonoBehaviour
    {
        [SerializeField] private Camera worldCamera;
        [SerializeField] private BoardView boardView;

        /// <summary>Raised when the player taps a cell on the board.</summary>
        public event Action<Vector2Int> CellTapped;

        private void Update()
        {
            Pointer pointer = Pointer.current;

            if (pointer == null || !pointer.press.wasPressedThisFrame)
                return;

            Vector2 screenPosition = pointer.position.ReadValue();
            Vector3 worldPosition = worldCamera.ScreenToWorldPoint(screenPosition);

            if (boardView.TryGetCell(worldPosition, out Vector2Int cell))
                CellTapped?.Invoke(cell);
        }
    }
}