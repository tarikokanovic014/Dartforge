using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DartGame
{
    /// <summary>Stores the player's dart designs as JSON in the persistent data folder.</summary>
    public class DartLibrary
    {
        [Serializable]
        class Data
        {
            public int version = 1;
            public string activeId = "";
            public List<DartDesign> designs = new List<DartDesign>();
        }

        Data m_Data = new Data();
        readonly string m_Path;

        public event Action Changed;

        public DartLibrary(string path = null)
        {
            m_Path = path ?? Path.Combine(Application.persistentDataPath, "dart_designs.json");
            Load();
        }

        public IReadOnlyList<DartDesign> Designs => m_Data.designs;

        public string ActiveId
        {
            get => m_Data.activeId;
            set
            {
                m_Data.activeId = value;
                Save();
            }
        }

        public DartDesign Active => Get(m_Data.activeId) ?? (m_Data.designs.Count > 0 ? m_Data.designs[0] : null);

        public DartDesign Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var d in m_Data.designs)
                if (d.id == id) return d;
            return null;
        }

        public DartDesign GetOrDefault(string id) => Get(id) ?? Active;

        public void Store(DartDesign design)
        {
            design.Validate();
            for (int i = 0; i < m_Data.designs.Count; i++)
            {
                if (m_Data.designs[i].id == design.id)
                {
                    m_Data.designs[i] = design;
                    Save();
                    return;
                }
            }
            m_Data.designs.Add(design);
            Save();
        }

        public bool Delete(string id)
        {
            if (m_Data.designs.Count <= 1) return false;
            int removed = m_Data.designs.RemoveAll(d => d.id == id);
            if (removed > 0)
            {
                if (m_Data.activeId == id) m_Data.activeId = m_Data.designs[0].id;
                Save();
            }
            return removed > 0;
        }

        public string UniqueName(string baseName)
        {
            string name = baseName;
            int n = 2;
            while (m_Data.designs.Exists(d => d.name == name))
                name = baseName + " " + n++;
            return name;
        }

        void Load()
        {
            try
            {
                if (File.Exists(m_Path))
                {
                    var data = JsonUtility.FromJson<Data>(File.ReadAllText(m_Path));
                    if (data != null && data.designs != null && data.designs.Count > 0)
                    {
                        foreach (var d in data.designs) d.Validate();
                        m_Data = data;
                        return;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("DartGame: could not read dart designs, using presets. " + e.Message);
            }

            m_Data = new Data { designs = DartCatalog.CreatePresets() };
            m_Data.activeId = m_Data.designs[0].id;
            Save();
        }

        public void Save()
        {
            try
            {
                File.WriteAllText(m_Path, JsonUtility.ToJson(m_Data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("DartGame: could not save dart designs. " + e.Message);
            }
            Changed?.Invoke();
        }
    }
}
