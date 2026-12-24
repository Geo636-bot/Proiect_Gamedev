using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// one recipe on the HUD: icon, key and cost
public class CraftCardUI : MonoBehaviour
{
    [SerializeField] private RectTransform content;
    [SerializeField] private Image background;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text woodText;
    [SerializeField] private TMP_Text stoneText;
    [SerializeField] private GameObject stoneCost;

    [Header("Colors")]
    [SerializeField] private Color normalColor = new Color(0f, 0f, 0f, 0.45f);
    [SerializeField] private Color doneColor = new Color(0.20f, 0.45f, 0.24f, 0.75f);
    [SerializeField] private Color failColor = new Color(0.62f, 0.16f, 0.14f, 0.85f);
    [SerializeField] private Color missingColor = new Color(0.95f, 0.42f, 0.36f, 1f);

    private Coroutine blinkRoutine;

    public void Show(PlayerInventory inventory, int wood, int stone)
    {
        bool hasWood = inventory.GetCount(ResourceType.Wood) >= wood;
        bool hasStone = inventory.GetCount(ResourceType.Stone) >= stone;

        woodText.text = wood.ToString();
        woodText.color = hasWood ? Color.white : missingColor;
        stoneText.text = stone.ToString();
        stoneText.color = hasStone ? Color.white : missingColor;
        stoneCost.SetActive(stone > 0);
        group.alpha = hasWood && hasStone ? 1f : 0.6f;
    }

    public void PlayDone()
    {
        Blink(doneColor, 0f);
    }

    public void PlayFail()
    {
        Blink(failColor, 7f);
    }

    void OnDisable()
    {
        blinkRoutine = null;
        content.anchoredPosition = Vector2.zero;
        background.color = normalColor;
    }

    private void Blink(Color color, float shake)
    {
        if (!isActiveAndEnabled)
        {
            return;
        }
        if (blinkRoutine != null)
        {
            StopCoroutine(blinkRoutine);
        }
        blinkRoutine = StartCoroutine(BlinkRoutine(color, shake));
    }

    private IEnumerator BlinkRoutine(Color color, float shake)
    {
        const float Duration = 0.35f;
        for (float time = 0f; time < Duration; time += Time.deltaTime)
        {
            float left = 1f - time / Duration;
            background.color = Color.Lerp(normalColor, color, left);
            content.anchoredPosition = Vector2.right * (Mathf.Sin(time * 60f) * shake * left);
            yield return null;
        }
        content.anchoredPosition = Vector2.zero;
        background.color = normalColor;
        blinkRoutine = null;
    }
}
