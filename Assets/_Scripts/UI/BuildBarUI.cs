using UnityEngine;
using UnityEngine.InputSystem;

// build pieces above the quick bar
public class BuildBarUI : MonoBehaviour
{
    [SerializeField] private GameObject row;
    [SerializeField] private BuildCardUI cardTemplate;

    [Header("Next to the mouse")]
    [SerializeField] private RectTransform costLabel;
    [SerializeField] private CraftCostUI cost;
    [SerializeField] private Vector2 costOffset = new Vector2(34f, 34f);

    private PlayerInventory inventory;
    private PlayerModes modes;
    private BaseBuilder builder;
    private BuildCardUI[] cards;
    private Canvas canvas;

    public void Initialize(PlayerInventory targetInventory, PlayerModes targetModes, BaseBuilder targetBuilder)
    {
        inventory = targetInventory;
        modes = targetModes;
        builder = targetBuilder;
        canvas = GetComponentInParent<Canvas>().rootCanvas;
        cards = new BuildCardUI[builder.Pieces.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i] = Instantiate(cardTemplate, cardTemplate.transform.parent);
            cards[i].Setup(builder, i);
        }
        cardTemplate.gameObject.SetActive(false);

        inventory.SlotsChanged += Refresh;
        modes.Changed += OnModeChanged;
        builder.SelectionChanged += Refresh;
        OnModeChanged(modes.Current);
    }

    void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.SlotsChanged -= Refresh;
        }
        if (modes != null)
        {
            modes.Changed -= OnModeChanged;
        }
        if (builder != null)
        {
            builder.SelectionChanged -= Refresh;
        }
    }

    private void OnModeChanged(PlayerMode mode)
    {
        row.SetActive(mode == PlayerMode.Build);
        costLabel.gameObject.SetActive(false);
        Refresh();
    }

    private void Refresh()
    {
        if (!row.activeSelf)
        {
            return;
        }
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].Show(i == builder.Selected, inventory);
        }
    }

    // must run after BaseBuilder
    void LateUpdate()
    {
        if (builder == null)
        {
            return;
        }

        bool isVisible = row.activeSelf && builder.IsDrawing && builder.LineCost > 0;
        if (costLabel.gameObject.activeSelf != isVisible)
        {
            costLabel.gameObject.SetActive(isVisible);
        }
        if (!isVisible || Mouse.current == null)
        {
            return;
        }

        cost.Show(builder.LineMaterial.Icon, builder.LineCost, builder.HasEnough);
        Vector2 mouse = Mouse.current.position.ReadValue();
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)costLabel.parent, mouse, uiCamera, out Vector2 position);
        costLabel.anchoredPosition = position + costOffset;
    }
}
