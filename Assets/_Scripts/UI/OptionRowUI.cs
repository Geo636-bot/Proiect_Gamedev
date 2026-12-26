using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// one settings row with two arrows
public class OptionRowUI : Selectable
{
    [SerializeField] private TMP_Text valueText;
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;
    [SerializeField, Range(0f, 1f)] private float lockedAlpha = 0.35f;

    public int Index { get; private set; }

    private string[] values = { };
    private Action<int> onChanged;

    protected override void Awake()
    {
        base.Awake();
        leftButton.onClick.AddListener(StepLeft);
        rightButton.onClick.AddListener(StepRight);
    }

    protected override void OnDestroy()
    {
        leftButton.onClick.RemoveListener(StepLeft);
        rightButton.onClick.RemoveListener(StepRight);
        base.OnDestroy();
    }

    public void Setup(string[] newValues, int index, Action<int> changed)
    {
        values = newValues;
        onChanged = changed;
        Index = Mathf.Clamp(index, 0, values.Length - 1);
        Refresh();
    }

    // shows a value that cannot change
    public void Lock(string value)
    {
        values = new[] { value };
        onChanged = null;
        Index = 0;
        Refresh();
    }

    public override void OnMove(AxisEventData eventData)
    {
        if (eventData.moveDir == MoveDirection.Left)
        {
            StepLeft();
        }
        else if (eventData.moveDir == MoveDirection.Right)
        {
            StepRight();
        }
        else
        {
            base.OnMove(eventData);
        }
    }

    private void StepLeft()
    {
        Step(-1);
    }

    private void StepRight()
    {
        Step(1);
    }

    private void Step(int step)
    {
        int next = Mathf.Clamp(Index + step, 0, values.Length - 1);
        if (next != Index)
        {
            Index = next;
            Refresh();
            onChanged?.Invoke(Index);
        }
    }

    private void Refresh()
    {
        bool isLocked = onChanged == null;
        valueText.text = values[Index];
        valueText.alpha = isLocked ? lockedAlpha : 1f;
        leftButton.interactable = !isLocked && Index > 0;
        rightButton.interactable = !isLocked && Index < values.Length - 1;
    }
}
