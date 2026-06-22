using Newtonsoft.Json;
using System.Collections.Generic;

namespace AsanaInterface.Models
{
    /// <summary>
    /// Model used to hold the id and options of a custom field
    /// </summary>
    public class EnumOptions
    {
        [JsonProperty("gid")]
        public string Id { get; set; }
        [JsonProperty("enum_options")]
        public List<EnumValue> Options { get; set; }        
    }
}
