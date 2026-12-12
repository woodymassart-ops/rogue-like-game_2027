using System;
using System.Collections.Generic;
using RogueLikeGame.Gameplay.Combat;
using UnityEngine;

namespace RogueLikeGame.Data
{

    public abstract class GameEntry : ScriptableObject
    {
        [field: SerializeField] public string Id { get; private set; }
        [field: SerializeField] public string DisplayName { get; private set; }

        protected void Identify(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        public List<string> Validate()
        {
            var errors = new List<string>();
            Check(errors, new HashSet<GameEntry>());
            return errors;
        }

        internal void Check(List<string> errors, HashSet<GameEntry> path)
        {
            if (!path.Add(this))
            {
                errors.Add($"{Id} : cycle d’invocation.");
                return;
            }
            if (string.IsNullOrWhiteSpace(Id)) errors.Add($"{DisplayName} : identifiant vide.");
            if (string.IsNullOrWhiteSpace(DisplayName)) errors.Add($"{Id} : nom vide.");
            CheckFields(errors, path);
            path.Remove(this);
        }

        protected abstract void CheckFields(List<string> errors, HashSet<GameEntry> path);

        protected void RequireValid()
        {
            var errors = Validate();
            if (errors.Count != 0) throw new InvalidOperationException(string.Join("\n", errors));
        }

        protected static bool Defined<T>(T value) where T : Enum => Enum.IsDefined(typeof(T), value);
    }
}
