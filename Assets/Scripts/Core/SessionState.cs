using System;
using UnityEngine;

namespace VRScavengerHunt
{   
    /// <summary>
    /// Represents the different states a game session can be in.
    /// </summary>
    public enum SessionState
    {
        NotStarted, // The game session has not started yet.
        Active, // The game session is currently active.
        Paused, // The game session is currently paused.
        Won, // The player has won the game session.
        TimeExpired, // The game session ended because the time limit was reached.
        Lost, // The player has lost the game session.
        Exited, // The player has exited the game session.
        Error // The game session is in an error state.
    }
}