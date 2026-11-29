using System.Collections.Generic;
using CosmosMerge.Audio;
using CosmosMerge.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CosmosMerge.Gameplay
{
    /// <summary>
    /// Adds joyful tactile interactivity across gameplay: poking settled orbs makes them
    /// jelly-bounce with musical notes, and tapping open sky/sides spawns glowing ripples & chimes.
    /// </summary>
    public class InteractiveToyController : MonoBehaviour
    {
        private readonly List<Collider2D> _overlapHits = new List<Collider2D>(4);

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing) return;

            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;

            Vector2 screenPos = pointer.position.ReadValue();
            if (IsOverUi(screenPos)) return;

            var cam = Camera.main;
            if (cam == null) return;

            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            world.z = 0f;

            // Check if player poked an already-dropped settled orb
            int hits = Physics2D.OverlapPoint(world, ContactFilter2D.noFilter, _overlapHits);
            for (int i = 0; i < hits; i++)
            {
                if (_overlapHits[i] != null && _overlapHits[i].TryGetComponent<MergeItem>(out var orb))
                {
                    if (orb.HasBeenDropped)
                    {
                        orb.PlayPokeBounce();
                        gm.Vfx?.PlayTapRipple(orb.transform.position, orb.TierData != null ? orb.TierData.accentColor : Palette.NeonCyan,
                            orb.TierData != null ? orb.TierData.radius * 2.4f : 0.7f);
                        return;
                    }
                }
            }

            // Tapping open ambient sky outside the jar walls produces sparkles & a musical note
            if (Mathf.Abs(world.x) > gm.jarHalfWidth + 0.15f)
            {
                Color themeTint = gm.ActiveTheme != null && gm.ActiveTheme.themeId == "fruits"
                    ? Palette.FeverGold
                    : (gm.ActiveTheme != null && gm.ActiveTheme.themeId == "ocean" ? Palette.OceanAqua : Palette.NeonCyan);
                gm.Vfx?.PlayTapRipple(world, themeTint, 0.85f);
                AudioManager.Instance?.PlayPlanetPoke(Random.Range(0, 8));
            }
        }

        private static bool IsOverUi(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;
            var results = new System.Collections.Generic.List<RaycastResult>(4);
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPos }, results);
            return results.Count > 0;
        }
    }
}
