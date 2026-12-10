#nullable enable
using System;
using UnityEngine;

namespace VRScavengerHunt 
{
    /// <summary>
    /// Represents the difficulty levels available in the game.
    /// Provides conversions to/from int and string.
    /// </summary>
    [Serializable]
    public readonly struct Difficulty : IEquatable<Difficulty>, IComparable<Difficulty>, ISerializationCallbackReceiver
    {
        [SerializeField]
        private readonly int _value;

        [SerializeField]
        private readonly DifficultyValue _difficultyValue; // Cached DifficultyValue corresponding to the integer value

        // Predefined difficulty values
        public static readonly Difficulty Error = new(0); // Error difficulty
        public static readonly Difficulty None = new(1); // None difficulty
        public static readonly Difficulty All = new(2); // All difficulty
        public static readonly Difficulty Practice = new(3); // Practice difficulty
        public static readonly Difficulty Easy = new(4); // Easy difficulty
        public static readonly Difficulty Medium = new(5); // Medium difficulty
        public static readonly Difficulty Hard = new(6); // Hard difficulty

        internal Difficulty(DifficultyValue difficultyValue)
        {
            _difficultyValue = difficultyValue;
            _value = difficultyValue switch
            {
                DifficultyValue.Error => 0,
                DifficultyValue.None => 1,
                DifficultyValue.All => 2,
                DifficultyValue.Practice => 3,
                DifficultyValue.Easy => 4,
                DifficultyValue.Medium => 5,
                DifficultyValue.Hard => 6,
                _ => 0
            };
        }

        private Difficulty(int value)
        {
            _value = value;
            switch (value)
            {
                case 0: 
                    _difficultyValue = DifficultyValue.Error;
                    break;
                case 1: 
                    _difficultyValue = DifficultyValue.None;
                    break;
                case 2: 
                    _difficultyValue = DifficultyValue.All;
                    break;
                case 3: 
                    _difficultyValue = DifficultyValue.Practice;
                    break;
                case 4: 
                    _difficultyValue = DifficultyValue.Easy;
                    break;
                case 5: 
                    _difficultyValue = DifficultyValue.Medium;
                    break;
                case 6: 
                    _difficultyValue = DifficultyValue.Hard;
                    break;
                default: 
                    _difficultyValue = DifficultyValue.Error;
                    break;
            }
        }
        public DifficultyValue DifficultyValue 
        {
            get
            {
                return _difficultyValue;
            }
        }

        /// <summary>
        /// Gets the underlying integer value of the difficulty.
        /// </summary>
        public int Value => _value;

        /// <summary>
        /// Checks if this difficulty is a playable game difficulty (not Error, None, or All).
        /// </summary>
        public bool IsPlayable => _value >= 3 && _value <= 6;

        // Implicit conversions
        public static implicit operator int(Difficulty d) => d._value;
        public static implicit operator string(Difficulty d) => d.ToString();
        public static implicit operator Difficulty(int value) => new Difficulty(value);
        public static implicit operator Difficulty(string value) => Parse(value);
        public static implicit operator Difficulty(DifficultyValue value) => new Difficulty(value);
        public static implicit operator DifficultyValue(Difficulty value) => value.DifficultyValue;

        /// <summary>
        /// Parses a string to a Difficulty value.
        /// </summary>
        public static Difficulty Parse(string value)
        {
            if (string.IsNullOrEmpty(value))
                return None;

            return value.Trim().ToLowerInvariant() switch
            {
                "error" or "0" => Error,
                "none" or "1" => None,
                "all" or "2" => All,
                "practice" or "3" => Practice,
                "easy" or "4" => Easy,
                "medium" or "5" => Medium,
                "hard" or "6" => Hard,
                _ => None
            };
        }

        /// <summary>
        /// Tries to parse a string to a Difficulty value.
        /// </summary>
        public static bool TryParse(string value, out Difficulty difficulty)
        {
            difficulty = Parse(value);
            return difficulty != None || value?.Trim().ToLowerInvariant() == "none" || value == "1";
        }

        public override string ToString()
        {
            return _value switch
            {
                0 => "Error",
                1 => "None",
                2 => "All",
                3 => "Practice",
                4 => "Easy",
                5 => "Medium",
                6 => "Hard",
                _ => "Unknown"
            };
        }

        public bool Equals(Difficulty other) => _value == other._value;
        public override bool Equals(object? obj) => obj is Difficulty other && Equals(other);
        public override int GetHashCode() => _value;
        public int CompareTo(Difficulty other) => _value.CompareTo(other._value);

        public static bool operator ==(Difficulty left, DifficultyValue right) => left._difficultyValue == right;
        public static bool operator !=(Difficulty left, DifficultyValue right) => left._difficultyValue != right;
        public static bool operator ==(DifficultyValue left, Difficulty right) => left == right._difficultyValue;
        public static bool operator !=(DifficultyValue left, Difficulty right) => left != right._difficultyValue;
        public static bool operator ==(Difficulty left, Difficulty right) => left._value == right._value;
        public static bool operator !=(Difficulty left, Difficulty right) => left._value != right._value;
        public static bool operator <(Difficulty left, Difficulty right) => left._value < right._value;
        public static bool operator <=(Difficulty left, Difficulty right) => left._value <= right._value;
        public static bool operator >(Difficulty left, Difficulty right) => left._value > right._value;
        public static bool operator >=(Difficulty left, Difficulty right) => left._value >= right._value;

        // Unity Serialization Support
        public void OnBeforeSerialize()
        {
        }
        public void OnAfterDeserialize()
        {
        }
    }
}
