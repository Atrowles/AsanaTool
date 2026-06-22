using Newtonsoft.Json;
using System.Collections.Generic;

namespace AsanaInterface.Models
{
    public class Data<T> where T : class
    {
        [JsonProperty("data")]
        public List<T> DataItems { get; set; }
        [JsonProperty("next_page")]
        public NextPage NextPageItem { get; set; }
    }
}
