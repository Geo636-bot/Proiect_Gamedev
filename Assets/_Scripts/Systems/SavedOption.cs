using System;
using UnityEngine;

// a setting kept between runs
public class SavedOption
{
    private readonly string key;
    private readonly int standard;

    public event Action Changed;

    public SavedOption(string key, int standard)
    {
        this.key = key;
        this.standard = standard;
    }

    public bool IsOn => Value > 0;

    public int Value
    {
        get => PlayerPrefs.GetInt(key, standard);
        set
        {
            PlayerPrefs.SetInt(key, value);
            Changed?.Invoke();
        }
    }
}
