using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CollectionManager.Models;

    public class CustomColumnDefinition
    {
        public string Name { get; set; } = string.Empty;
        public CustomColumnType Type { get; set; } = CustomColumnType.Text;
        public List<string> SelectOptions { get; set; } = new();

        public string Serialize()
        {
            var options = string.Join("|", SelectOptions);
            return $"{Name}§{(int)Type}§{options}";
        }

        public static CustomColumnDefinition Deserialize(string data)
        {
            var parts = data.Split('§');
            var def = new CustomColumnDefinition
            {
                Name = parts.Length > 0 ? parts[0] : "",
                Type = parts.Length > 1 && int.TryParse(parts[1], out var t) ? (CustomColumnType)t : CustomColumnType.Text
            };
            if (parts.Length > 2 && !string.IsNullOrEmpty(parts[2]))
                def.SelectOptions = parts[2].Split('|').ToList();
            return def;
        }
    }

