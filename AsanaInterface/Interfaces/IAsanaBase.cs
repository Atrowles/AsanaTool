using AsanaInterface.Models;
using System.Threading.Tasks;

namespace AsanaInterface.Interfaces
{
    public interface IAsanaBase
    {
        public Task<Data<DataItem>> GetMemberPortalTeamAsync();
        public Task<bool> UpdateCustomFieldAsync(string fieldId, CustomFieldUpdateData model);
        public Task<Data<DataItem>> GetSprintTeamAsync();
        public Task<Data<DataItem>> GetTasksByProjectAsync(string projectId, string nextPage="");
        public Task<Data<DataItem>> GetProjectSectionsAsync(string projectId);
        public Task<Project> GetProjectAsync(string projectId);
        public Task<EnumOptions> GetCustomFieldEnumsAsync(string customFieldId);
        public Task<bool> UpdateTaskAsync(string update, string taskId);
        public Task<TaskItem> GetTaskAsync(string taskId);
        public Task<Data<DataItem>> GetTeamProjectsAsync(string teamId);
        Task<Data<DataItem>> GetMultipleTasksAsync(string projId, string completedSince, string nextPage = "");
    }
}
