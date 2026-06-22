using AsanaInterface.Models;
using System.Collections.Generic;

namespace AsanaInterface.Interfaces
{
    public interface IAsanaService
    {
        public Data<DataItem> GetAsanaSprintTeam();
        public List<Project> GetAsanaProjects(Data<DataItem> teamData);
        public List<UpdateDTO> GetAsanaTasksForUpdate(List<Project> projects);
        public List<UpdateDTO> GetAsanaIDsForUpdate();
        public List<string> UpdateAsanaTasks(List<UpdateDTO> updates);
        
    }
}
