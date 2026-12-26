using Newtonsoft.Json;
using Project.Tools.DictionaryHelp;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project.Tools.SOHelp
{
    public class LevelsData : SOLoader<LevelsData>
    {
        public LevelDataPreset levelPreset = new LevelDataPreset();
        public List<LevelDataPreset> levelPresets = new List<LevelDataPreset>();
        public SerializableDictionary<int, LevelDataPreset> levelPresetsDictionary = new SerializableDictionary<int, LevelDataPreset>();
    }

    [Serializable]
    public class LevelDataPreset
    {
        public int index;
        public string name;

        public Sprite logo;
        public GameObject gameObject;
        public Transform transform;

        public Vector3 initialPosition;
        public Quaternion rotation;

        [JsonIgnore] public Color color;
    }
}
