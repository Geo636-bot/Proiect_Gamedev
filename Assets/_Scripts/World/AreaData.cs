using System;
using UnityEngine;

// what grows in one map area
[CreateAssetMenu(fileName = "NewArea", menuName = "Game/Area")]
public class AreaData : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public GameObject prefab;
        [Min(0)] public int count;
        [Min(0f)] public float nearest; // fire distance, 0 uses area value
    }

    [SerializeField, Range(0f, 360f)] private float direction; // degrees, 0 is north
    [SerializeField, Range(0f, 360f)] private float angle = 90f; // 360 is all around the fire
    [SerializeField, Min(0f)] private float nearest = 30f;
    [SerializeField, Min(0f)] private float furthest = 180f;
    [SerializeField] private Entry[] entries;
    [SerializeField] private GameObject landmark; // optional, at the trail end
    [SerializeField] private Vector3 landmarkPosition;

    public float Direction => direction;
    public float Angle => angle;
    public float Nearest => nearest;
    public float Furthest => furthest;
    public Entry[] Entries => entries;
    public GameObject Landmark => landmark;
    public Vector3 LandmarkPosition => landmarkPosition;
}
