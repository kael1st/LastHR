using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FarmingSystem
{
    /// <summary>
    /// Smooth hover and keyboard-selection highlight effect for Main Menu buttons.
    /// Highlights whichever button is under the cursor or selected via arrow keys.
    /// </summary>
    public class MenuButtonHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image borderImage;
        [SerializeField] private Text labelText;

        [Header("Colors")]
        [SerializeField] private Color normalBgColor = new Color(0.14f, 0.135f, 0.16f, 0.56f);
        [SerializeField] private Color hoverBgColor = new Color(0.84f, 0.57f, 0.16f, 0.90f);
        [SerializeField] private Color normalBorderColor = new Color(0.55f, 0.52f, 0.48f, 0.38f);
        [SerializeField] private Color hoverBorderColor = new Color(1.0f, 0.85f, 0.45f, 0.95f);
        [SerializeField] private Color normalTextColor = new Color(0.92f, 0.90f, 0.86f, 1f);
        [SerializeField] private Color hoverTextColor = Color.white;

        [Header("Animation")]
        [SerializeField] private float transitionSpeed = 12f;
        [SerializeField] private float hoverScale = 1.035f;

        private bool isPointerOver;
        private bool isKeyboardSelected;
        private float blend;

        public System.Action<MenuButtonHoverEffect> OnHovered;

        public void Configure(
            Image bg,
            Image border,
            Text label,
            Color normBg,
            Color hovBg,
            Color normBorder,
            Color hovBorder,
            Color normText,
            Color hovText)
        {
            backgroundImage = bg;
            borderImage = border;
            labelText = label;
            normalBgColor = normBg;
            hoverBgColor = hovBg;
            normalBorderColor = normBorder;
            hoverBorderColor = hovBorder;
            normalTextColor = normText;
            hoverTextColor = hovText;
            ApplyBlend(0f);
        }

        public void SetKeyboardSelected(bool selected)
        {
            isKeyboardSelected = selected;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isPointerOver = true;
            AudioManager.Play(SFXType.UIHover, 0.7f, 0.04f);
            OnHovered?.Invoke(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isPointerOver = false;
        }

        private void OnDisable()
        {
            isPointerOver = false;
            isKeyboardSelected = false;
            blend = 0f;
            ApplyBlend(0f);
        }

        private void Update()
        {
            float target = (isPointerOver || isKeyboardSelected) ? 1f : 0f;
            if (!Mathf.Approximately(blend, target))
            {
                blend = Mathf.MoveTowards(blend, target, Time.unscaledDeltaTime * transitionSpeed);
                ApplyBlend(blend);
            }
        }

        private void ApplyBlend(float t)
        {
            if (backgroundImage != null)
                backgroundImage.color = Color.Lerp(normalBgColor, hoverBgColor, t);
            if (borderImage != null)
                borderImage.color = Color.Lerp(normalBorderColor, hoverBorderColor, t);
            if (labelText != null)
                labelText.color = Color.Lerp(normalTextColor, hoverTextColor, t);

            float s = Mathf.Lerp(1f, hoverScale, t);
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
