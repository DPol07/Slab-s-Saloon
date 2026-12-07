using UnityEngine;

namespace SlabsSaloon.Table
{
    /// <summary>
    /// The central card table. Holds the seven seat anchors that the future card game
    /// will use for player positions, card layouts and camera views.
    /// </summary>
    public class CardTable : MonoBehaviour
    {
        public const int MaxSeats = 7;

        [Tooltip("Seats in clockwise order when viewed from above. Seat 0 faces the saloon entrance.")]
        public PlayerSeat[] seats = new PlayerSeat[MaxSeats];

        [Tooltip("How many seats the current prototype game uses (the rest are scenery for now).")]
        [Range(4, MaxSeats)] public int prototypePlayerCount = 4;

        [Tooltip("Height of the felt playing surface in world units relative to the table root.")]
        public float feltHeight = 0.805f;

        public int SeatCount => seats != null ? seats.Length : 0;

        public PlayerSeat GetSeat(int index)
        {
            if (seats == null || index < 0 || index >= seats.Length) return null;
            return seats[index];
        }

        public Vector3 FeltCentre => transform.position + Vector3.up * feltHeight;

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (seats == null) return;
            foreach (var seat in seats)
            {
                if (seat == null) continue;
                Gizmos.color = seat.usedInPrototype ? new Color(1f, 0.8f, 0.2f) : new Color(0.6f, 0.6f, 0.6f);
                if (seat.cardAnchor != null) Gizmos.DrawWireCube(seat.cardAnchor.position, new Vector3(0.5f, 0.01f, 0.35f));
                if (seat.seatView != null) Gizmos.DrawLine(seat.seatView.position, FeltCentre);
            }
        }
#endif
    }
}
