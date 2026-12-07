using UnityEngine;

namespace SlabsSaloon.Table
{
    /// <summary>
    /// One of the seven positions around the card table.
    /// </summary>
    public class PlayerSeat : MonoBehaviour
    {
        [Range(0, CardTable.MaxSeats - 1)] public int seatIndex;

        [Tooltip("True for the seats used by the initial four-player game.")]
        public bool usedInPrototype;

        [Tooltip("First-person eye position and direction when seated here.")]
        public Transform seatView;

        [Tooltip("Where this player's hand/tableau will be laid out on the felt. Forward points to the table centre.")]
        public Transform cardAnchor;

        [Tooltip("Where a player stands after leaving the seat.")]
        public Transform standPoint;
    }
}
