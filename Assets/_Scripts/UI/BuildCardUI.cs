using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// one piece in the build row
public class BuildCardUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image background;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text keyText;
    [SerializeField] private CraftCostUI cost;
    [SerializeField] private Color normalColor = new Color(0.04f, 0.05f, 0.07f, 0.68f);
    [SerializeField] private Color selectedColor = new Color(0.62f, 0.46f, 0.12f, 0.9f);

    private BaseBuilder builder;
    private PieceData piece;
    private int number;

    public void Setup(BaseBuilder targetBuilder, int pieceNumber)
    {
        builder = targetBuilder;
        number = pieceNumber;
        piece = builder.Pieces[number];
        icon.sprite = piece.Icon;
        keyText.text = (number + 1).ToString();
    }

    public void Show(bool isSelected, PlayerInventory inventory)
    {
        bool hasEnough = inventory.GetCount(piece.Material.Type) >= piece.Price;
        background.color = isSelected ? selectedColor : normalColor;
        icon.color = new Color(1f, 1f, 1f, hasEnough ? 1f : 0.4f);
        cost.Show(piece.Material.Icon, piece.Price, hasEnough);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            builder.Select(number);
        }
    }
}
