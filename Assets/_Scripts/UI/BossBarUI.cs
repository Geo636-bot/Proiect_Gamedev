using TMPro;
using UnityEngine;
using UnityEngine.UI;

// health bar of bosses and elites
public class BossBarUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform fill;
    [SerializeField] private RectTransform trail; // shows how much was just lost
    [SerializeField] private TMP_Text numbers;
    [SerializeField] private Image[] dots;
    [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.22f);
    [SerializeField] private Color parriedColor = new Color(1f, 0.74f, 0.28f, 1f);
    [SerializeField] private float trailSpeed = 0.35f;
    [SerializeField] private float fadeSpeed = 1.2f;

    private Monster monster;
    private float shownHealth;

    void Awake()
    {
        group.alpha = 0f;
        Boss.Appeared += Show;
        Monster.EliteAppeared += Show;
        Monster.Hurt += OnHurt;
    }

    void OnDestroy()
    {
        Boss.Appeared -= Show;
        Monster.EliteAppeared -= Show;
        Monster.Hurt -= OnHurt;
    }

    private static bool IsThere(Monster target)
    {
        return target != null && target.Health > 0 && !target.IsLeaving;
    }

    // shows the last elite hit
    private void OnHurt(Monster hit)
    {
        if (hit.IsElite && hit != monster)
        {
            Show(hit);
        }
    }

    private void Show(Monster newMonster)
    {
        // the boss is more important
        if (monster is Boss && monster.Health > 0 && !(newMonster is Boss))
        {
            return;
        }
        monster = newMonster;
        shownHealth = (float)monster.Health / monster.MaxHealth;
        foreach (Image dot in dots)
        {
            dot.gameObject.SetActive(monster is Boss);
        }
    }

    void Update()
    {
        if (!IsThere(monster))
        {
            Monster other = Monster.Alive.Find(candidate => candidate.IsElite && IsThere(candidate));
            if (other != null)
            {
                Show(other);
            }
        }
        bool isAlive = IsThere(monster);
        group.alpha = Mathf.MoveTowards(group.alpha, isAlive ? 1f : 0f, fadeSpeed * Time.deltaTime);
        if (monster == null)
        {
            return;
        }

        float health = (float)monster.Health / monster.MaxHealth;
        shownHealth = Mathf.MoveTowards(Mathf.Max(shownHealth, health), health, trailSpeed * Time.deltaTime);
        numbers.text = $"{monster.Health} / {monster.MaxHealth}";
        fill.anchorMax = new Vector2(health, 1f);
        trail.anchorMax = new Vector2(shownHealth, 1f);

        for (int i = 0; i < dots.Length && monster is Boss boss; i++)
        {
            bool isLit = boss.IsDown || i < boss.Stagger;
            dots[i].color = isLit ? parriedColor : emptyColor;
        }
    }
}
