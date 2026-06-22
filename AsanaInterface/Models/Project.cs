using Newtonsoft.Json;
using System;

namespace AsanaInterface.Models
{
    /// <summary>
    /// Model used to hold the details of a project
    /// </summary>
    public class Project
    {
        [JsonProperty("gid")]
        public string Id { get; set; }
        [JsonProperty("name")]
        public string Name { get; set; }
        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; }
        [JsonProperty("color")]
        public string Color { get; set; }

    }
}
