using Newtonsoft.Json;
using System.Collections.Generic;

namespace AsanaInterface.Models
{
    /// <summary>
    /// Model used to hold the details of a tasks custom fields
    /// </summary>
    public class TaskCustomFields
    {
        [JsonProperty("custom_fields")]
        public List<CustomField> CustomFields { get; set; }
        [JsonProperty("memberships")]
        public List<Membership> Memberships { get; set; }
        [JsonProperty("completed")]
        public bool Completed { get; set; }
    }
}
