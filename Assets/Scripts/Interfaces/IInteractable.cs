using System.Collections;
using System.Collections.Generic;
using UnityEngine;
// Contract implemented by any world object the Thief can interact with
// (doors, safe, switches, etc.).

using FalseAlarm.Player;

namespace FalseAlarm.Interfaces
{
    public interface IInteractable
    {
        /// <summary>Called when the Thief presses the interact key while in range.</summary>
        void Interact(ThiefController thief);

        /// <summary>Returns the hint text shown on the HUD (e.g., "Open Door", "Crack Safe").</summary>
        string GetInteractionPrompt();
    }
}
