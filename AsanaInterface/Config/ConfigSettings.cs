namespace AsanaInterface.Config
{
    public class ConfigSettings
    {
        public string AccessToken { get; set; }
        public string BaseUrl { get; set; }
        public string TeamId { get; set; }
        public string WebTeamIds { get; set; }
        public string MemberPortalId { get; set; }

        public string ProjectCustomField { get; set; }
        public string SprintCustomField { get; set; }
        public string TaskCustomField  { get; set; }
        //the default colour to use if we cant find a match for the project colour
        public string DefaultColour { get; set; }
        public string SprintName { get; set; }
        public string PortalName { get; set; }
        public string IgnoreList { get; set; }
        public string SprintColours { get; set; }
        public string AllowedSections { get; set; }
        public string AsanaIdCustomField { get; set; }
 }
}
