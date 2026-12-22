using System.Collections.Generic;
using UnityEngine;

namespace Necro
{
    /// <summary>
    /// Base for every crafting ingredient. Content is data: make a new asset (right-click > Create > Necro)
    /// and drop it in Assets/Necromancer/Resources/Necro to add it to the game with no code.
    /// </summary>
    public abstract class DefBase : ScriptableObject
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public Tag tags;
        public int stabilityCost;
        public List<StatModifier> modifiers = new List<StatModifier>();
        public List<Ability> abilities = new List<Ability>();
        public Color color = Color.white;
        [Tooltip("Optional art for visible parts. Unused in the base game; parts show as coloured blobs.")]
        public Sprite sprite;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string Name => string.IsNullOrEmpty(displayName) ? Id : displayName;
    }
}
