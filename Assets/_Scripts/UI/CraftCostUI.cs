using TMPro;
using UnityEngine;
using UnityEngine.UI;

// one item of a recipe cost
public class CraftCostUI : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text amountText;
    [SerializeField] private Color missingColor = new Color(1f, 0.52f, 0.44f, 1f);

    public void Show(Sprite sprite, int amount, bool enough)
    {
        icon.sprite = sprite;
        amountText.color = enough ? Color.white : missingColor;
        string text = amount.ToString();
        if (amountText.text != text)
        {
            // wider for bigger numbers
            amountText.text = text;
            float width = amountText.rectTransform.anchoredPosition.x + amountText.preferredWidth;
            ((RectTransform)transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }
    }
}
