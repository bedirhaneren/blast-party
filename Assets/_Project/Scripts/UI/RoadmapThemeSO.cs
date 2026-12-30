using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// One look for the level select roadmap: a segment of map art that stacks vertically without a
    /// seam, and where on that segment each level sits.
    ///
    /// The level select stacks segments from the bottom up and fills their slots in order, so a
    /// theme only describes one segment. A new theme (space, winter, ...) is a new segment image and
    /// a new asset of this type; the slot positions are read off the art.
    /// </summary>
    [CreateAssetMenu(fileName = "RoadmapTheme", menuName = "BlastParty/Roadmap Theme")]
    public class RoadmapThemeSO : ScriptableObject
    {
        [Tooltip("Map art for one segment. Its top edge must continue its bottom edge.")]
        public Sprite segmentSprite;

        [Tooltip("Where each level sits on one segment, bottom to top. " +
                 "x: 0 = left edge, 1 = right edge. y: 0 = bottom edge, 1 = top edge.")]
        public Vector2[] slots =
        {
            new Vector2(0.365f, 0.121f),
            new Vector2(0.690f, 0.374f),
            new Vector2(0.323f, 0.622f),
            new Vector2(0.687f, 0.876f),
        };

        [Tooltip("Level button size relative to the segment width.")]
        [Range(0.05f, 0.5f)] public float buttonWidthFraction = 0.2f;

        [Tooltip("Nudges each button from its slot, in fractions of the segment width. " +
                 "A small upward nudge makes the button sit on the pad instead of covering its rim.")]
        public Vector2 buttonOffset = new Vector2(0f, 0.012f);

        [Tooltip("How many segments of this theme to stack before the next theme in the list starts. " +
                 "The last theme in the list repeats for as long as there are levels.")]
        [Min(1)] public int segmentCount = 3;

        [Tooltip("Optional dark fade drawn under the header so the title stays readable over busy art.")]
        public Sprite headerFade;

        [Header("Level buttons")]
        [Tooltip("Round medallion drawn for a level you can play. Leave empty to keep the plain cards.")]
        public Sprite nodeUnlockedSprite;

        [Tooltip("Medallion for a locked level, with its padlock painted in.")]
        public Sprite nodeLockedSprite;

        [Tooltip("Used only when there is no locked medallion: dims the open one instead.")]
        public Color nodeLockedTint = new Color(0.45f, 0.42f, 0.55f, 1f);

        public float nodeNumberSize = 96f;
        public Color nodeNumberOutline = new Color(0.16f, 0.05f, 0.27f, 1f);

        [Tooltip("Where the stars sit, in button units from its centre (the button is 240 across).")]
        public float nodeStarsOffsetY = -108f;
        public float nodeStarSize = 66f;
        public float nodeStarSpacing = 62f;
        public float nodeStarCurve = 10f;
        public Color nodeStarEmpty = new Color(0.12f, 0.08f, 0.22f, 0.85f);

        public int SlotCount => slots != null ? slots.Length : 0;

        public bool IsUsable => segmentSprite != null && SlotCount > 0;

        /// <summary>Segment height for a given width, keeping the art's aspect ratio.</summary>
        public float SegmentHeight(float width)
        {
            var rect = segmentSprite.rect;
            return width * rect.height / rect.width;
        }
    }
}
