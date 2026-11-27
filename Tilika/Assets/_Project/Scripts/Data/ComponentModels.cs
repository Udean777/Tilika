using System;
using System.Collections.Generic;

namespace Tilika.Data
{
    /// <summary>
    /// Root wrapper matching the JSON schema in Resources/Data/laptop_components.json.
    /// </summary>
    [Serializable]
    public class ComponentDatabase
    {
        public List<ComponentInfo> components = new List<ComponentInfo>();
    }

    /// <summary>
    /// Educational information for a single laptop hardware component.
    /// </summary>
    [Serializable]
    public class ComponentInfo
    {
        public string id;
        public string name;
        public string category;
        public string function;
        public List<string> maintenance = new List<string>();
        public List<string> damageSymptoms = new List<string>();
        public List<ReferenceLink> references = new List<ReferenceLink>();
    }

    /// <summary>
    /// External educational reference link (article, blog, or YouTube video).
    /// </summary>
    [Serializable]
    public class ReferenceLink
    {
        public string title;
        public string type;
        public string url;
    }
}
