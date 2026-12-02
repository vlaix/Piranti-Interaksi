using UnityEngine;
using UnityEngine.UI;
using TirtaBorneo.Input;

namespace TirtaBorneo.UI
{
    /// <summary>
    /// Bottom-center Tilt Reticle showing live Pitch/Roll tilt relative to the +-20/+-22 deg trigger ring.
    /// </summary>
    public class TiltIndicatorUI : MonoBehaviour
    {
        [SerializeField] private PlayerInputRouter inputRouter;
        [SerializeField] private RectTransform dotRect;
        [SerializeField] private UnityEngine.UI.Image dotImage;
        [SerializeField] private UnityEngine.UI.Text angleReadoutText;
        [SerializeField] private float maxRadiusPx = 46f;

        private static readonly Color NeutralColor = new Color(1f, 0.85f, 0.35f, 0.95f);
        private static readonly Color TriggeredColor = new Color(0f, 0.92f, 1f, 1f);

        private void Update()
        {
            if (inputRouter == null)
            {
                return;
            }

            float roll = inputRouter.CurrentDeltaRoll;
            float pitch = inputRouter.CurrentDeltaPitch;

            float normX = roll / PlayerInputRouter.RollTriggerDeg;
            float normY = pitch / PlayerInputRouter.PitchTriggerDeg;

            Vector2 offset = new Vector2(normX, normY) * maxRadiusPx;
            float maxVisualRadius = maxRadiusPx * 1.15f;
            if (offset.magnitude > maxVisualRadius)
            {
                offset = offset.normalized * maxVisualRadius;
            }

            if (dotRect != null)
            {
                dotRect.anchoredPosition = offset;
            }

            bool triggered =
                Mathf.Abs(roll) >= PlayerInputRouter.RollTriggerDeg ||
                Mathf.Abs(pitch) >= PlayerInputRouter.PitchTriggerDeg;

            if (dotImage != null)
            {
                dotImage.color = triggered ? TriggeredColor : NeutralColor;
            }

            if (angleReadoutText != null)
            {
                angleReadoutText.text = $"R: {roll:+0;-0;0}°   P: {pitch:+0;-0;0}°";
            }
        }

        /// <summary>Assigns UI references cleanly from Editor setup.</summary>
        public void ConfigureReferences(
            PlayerInputRouter router,
            RectTransform dot,
            UnityEngine.UI.Image dotImg,
            UnityEngine.UI.Text readoutText,
            float radiusPx = 46f)
        {
            inputRouter = router;
            dotRect = dot;
            dotImage = dotImg;
            angleReadoutText = readoutText;
            maxRadiusPx = radiusPx;
        }
    }
}
