using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// one tool slot with level dots
public class GearSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private ItemData[] levels; // weakest to strongest
    [SerializeField] private bool isHiddenWhenMissing; // for boss drops
    [SerializeField] private Image background;
    [SerializeField] private Image icon;
    [SerializeField] private Image[] dots;
    [SerializeField] private GameObject upgradeArrow; // shown when an upgrade is possible

    [Header("Can be collected again and again")]
    [SerializeField] private ItemData counted;
    [SerializeField] private TMP_Text countText;

    [Header("Colors")]
    [SerializeField] private Color missingColor = new Color(0f, 0f, 0f, 0.45f);
    [SerializeField] private Color emptyDotColor = new Color(1f, 1f, 1f, 0.2f);
    [SerializeField] private Color dotColor = new Color(1f, 0.74f, 0.28f, 1f);
    [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.12f);
    [SerializeField] private Color newColor = new Color(1f, 0.74f, 0.28f, 0.95f);
    [SerializeField] private float popSeconds = 0.6f;
    [SerializeField] private float popScale = 1.8f;

    private int shownLevel = -2; // not shown yet, -1 means missing
    private int shownCount;

    public void Show(PlayerInventory inventory, PlayerCrafting crafting)
    {
        int level = System.Array.FindLastIndex(levels, item => inventory.GetCount(item.Type) > 0);
        int count = counted != null ? inventory.GetCount(counted.Type) : 0;
        SetActive(gameObject, level >= 0 || !isHiddenWhenMissing);
        SetActive(upgradeArrow, CanUpgrade(crafting));
        if (level == shownLevel && count == shownCount)
        {
            return;
        }

        bool isNew = (level > shownLevel || count > shownCount) && level >= 0;
        shownLevel = level;
        shownCount = count;
        if (countText != null)
        {
            countText.text = count > 0 ? $"+{count}" : string.Empty;
        }
        icon.sprite = levels[Mathf.Max(level, 0)].Icon;
        icon.color = level >= 0 ? Color.white : missingColor;
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i].gameObject.SetActive(levels.Length > 1 && i < levels.Length);
            dots[i].color = i <= level ? dotColor : emptyDotColor;
        }
        if (isNew && isActiveAndEnabled)
        {
            StopAllCoroutines();
            StartCoroutine(Pop());
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        InventoryUI.Current.ShowTooltip(levels[Mathf.Max(shownLevel, 0)], (RectTransform)transform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        InventoryUI.Current.HideTooltip();
    }

    private static void SetActive(GameObject thing, bool active)
    {
        if (thing.activeSelf != active)
        {
            thing.SetActive(active);
        }
    }

    private bool CanUpgrade(PlayerCrafting crafting)
    {
        foreach (RecipeData recipe in crafting.Recipes)
        {
            bool isMine = recipe.Result == counted || System.Array.IndexOf(levels, recipe.Result) >= 0;
            if (isMine && crafting.IsAvailable(recipe) && crafting.CanAfford(recipe))
            {
                return true;
            }
        }
        return false;
    }

    private IEnumerator Pop()
    {
        for (float time = 0f; time < popSeconds; time += Time.unscaledDeltaTime)
        {
            float left = 1f - time / popSeconds;
            icon.transform.localScale = Vector3.one * Mathf.Lerp(1f, popScale, left * left);
            background.color = Color.Lerp(normalColor, newColor, left);
            yield return null;
        }
        icon.transform.localScale = Vector3.one;
        background.color = normalColor;
    }

    void OnDisable()
    {
        icon.transform.localScale = Vector3.one;
        background.color = normalColor;
    }
}
