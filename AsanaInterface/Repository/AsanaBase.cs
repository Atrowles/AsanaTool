using AsanaInterface.Config;
using AsanaInterface.Interfaces;
using AsanaInterface.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AsanaInterface.Repository
{
    public class AsanaBase : IAsanaBase
    {
        private readonly ConfigSettings _configSettings;
        private readonly ILogger<AsanaBase> _logger;

        public AsanaBase(IOptions<ConfigSettings> configSettings, ILogger<AsanaBase> log)
        {
            _configSettings = configSettings.Value;
            _logger = log;
        }

        /// <summary>
        /// Get the data linked to the Member Portal
        /// </summary>
        /// <parms>
        /// </parms>
        /// <returns>Team data</returns>
        public async Task<Data<DataItem>> GetMemberPortalTeamAsync()
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + _configSettings.AccessToken);
            //the team id is set to Web Team Sprints
            using var response = await httpClient.GetAsync(_configSettings.BaseUrl + "/teams/" + _configSettings.MemberPortalId + "/projects/?archived=false");
            if (response.IsSuccessStatusCode)
            {
                string apiResponse = await response.Content.ReadAsStringAsync();

                Data<DataItem> teamData = JsonConvert.DeserializeObject<Data<DataItem>>(apiResponse);
                return teamData;
            }
            else
            {
                string errorResponse = await response.Content.ReadAsStringAsync();
                LogException(errorResponse, response);
                throw new HttpResponseException(response);
            }
        }
        /// <summary>
        /// Update the enums of a custom field
        /// </summary>
        /// <parms>
        /// the id of the custom field
        /// </parms>
        /// <returns>Team data</returns>
        public async Task<bool> UpdateCustomFieldAsync(string fieldId, CustomFieldUpdateData model)
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + _configSettings.AccessToken);
            //the team id is set to Web Team Sprints
            using (var response = await httpClient.PostAsJsonAsync(_configSettings.BaseUrl + "/custom_fields/" + fieldId + "/enum_options", model ))
            {
                if (response.IsSuccessStatusCode)
                {
                    _= await response.Content.ReadAsStringAsync();
                      
                    return true;
                }
                else
                {
                    string errorResponse = await response.Content.ReadAsStringAsync();
                    LogException(errorResponse, response);
                    throw new HttpResponseException(response);
                }
            }
        }

        /// <summary>
        /// Get the data linked to the Web Team Sprints Team
        /// </summary>
        /// <parms>
        /// </parms>
        /// <returns>Team data</returns>
        public async Task<Data<DataItem>> GetSprintTeamAsync()
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + _configSettings.AccessToken);
            //the team id is set to Web Team Sprints
            using (var response = await httpClient.GetAsync(_configSettings.BaseUrl + "/teams/"+ _configSettings.TeamId + "/projects/?archived=false"))
            {
                if (response.IsSuccessStatusCode)
                {
                    string apiResponse = await response.Content.ReadAsStringAsync();

                    Data<DataItem> teamData = JsonConvert.DeserializeObject<Data<DataItem>>(apiResponse);
                    return teamData;
                }
                else
                {
                    string errorResponse = await response.Content.ReadAsStringAsync();
                    LogException(errorResponse, response);
                    throw new HttpResponseException(response);
                }

            }
        }

        /// <summary>
        /// Get the Tasks linked to a given project
        /// </summary>
        /// <parms>
        /// string project id
        /// </parms>
        /// <returns>List of Tasks</returns>
        public async Task<Data<DataItem>> GetTasksByProjectAsync(string projectId, string nextPage="")
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + _configSettings.AccessToken);
            var requestUrl = _configSettings.BaseUrl + "/projects/" + projectId + "/tasks?limit=100";

            if (!string.IsNullOrEmpty(nextPage)) requestUrl = requestUrl + "&offset=" + nextPage;

            using (var response = await httpClient.GetAsync(requestUrl))
            {
                if (response.IsSuccessStatusCode)
                {
                    string apiResponse = await response.Content.ReadAsStringAsync();

                    Data<DataItem> taskData = JsonConvert.DeserializeObject<Data<DataItem>>(apiResponse);
                    return taskData;
                }
                else
                {
                    string errorResponse = await response.Content.ReadAsStringAsync();
                    LogException(errorResponse, response);
                    throw new HttpResponseException(response);
                }
            }
        }

        /// <summary>
        /// Get the sections linked to a project
        /// </summary>
        /// <parms>
        /// string project id
        /// </parms>
        /// <returns>List of sections</returns>
        public async Task<Data<DataItem>> GetProjectSectionsAsync(string projectId)
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + _configSettings.AccessToken);
            using (var response = await httpClient.GetAsync(_configSettings.BaseUrl + "/projects/" +projectId + "/sections?"))
            {
                if (response.IsSuccessStatusCode)
                {
                    string apiResponse = await response.Content.ReadAsStringAsync();

                    Data<DataItem> sectionData = JsonConvert.DeserializeObject<Data<DataItem>>(apiResponse);
                    return sectionData;
                }
                else
                {
                    string errorResponse = await response.Content.ReadAsStringAsync();
                    LogException(errorResponse, response);
                    throw new HttpResponseException(response);
                }
            }
        }

        /// <summary>
        /// Get a Projects details
        /// </summary>
        /// <parms>
        /// string project id
        /// </parms>
        /// <returns>A Project</returns>
        public async Task<Project> GetProjectAsync(string projectId)
        {
            Project p = new Project();
          
            using (var httpClient = new HttpClient())
            {
                httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + _configSettings.AccessToken);
                using (var response = await httpClient.GetAsync(_configSettings.BaseUrl + "/projects/" + projectId + "?archived=false"))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string apiResponse = await response.Content.ReadAsStringAsync();
                        var parsedObject = JObject.Parse(apiResponse);

                        //get the details
                        p.Id = parsedObject["data"]["gid"].ToString();
                        p.Name = parsedObject["data"]["name"].ToString();
                        p.CreatedAt = DateTime.Parse(parsedObject["data"]["created_at"].ToString());
                        p.Color = parsedObject["data"]["color"].ToString();

                        return p;
                    }
                    else
                    {
                        string errorResponse = await response.Content.ReadAsStringAsync();
                        LogException(errorResponse, response);
                        throw new HttpResponseException(response);
                    }
                }
            }
        }

        /// <summary>
        /// Get the Enums linked to a given Custom Field
        /// </summary>
        /// <parms>
        /// string custom field id
        /// </parms>
        /// <returns>Enum options</returns>
        public async Task<EnumOptions> GetCustomFieldEnumsAsync(string customFieldId)
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + _configSettings.AccessToken);
            using (var response = await httpClient.GetAsync(_configSettings.BaseUrl + "/custom_fields/" + customFieldId + "?"))
            {
                if (response.IsSuccessStatusCode)
                {
                    string apiResponse = await response.Content.ReadAsStringAsync();
                    CustomFieldItem enumData = JsonConvert.DeserializeObject<CustomFieldItem>(apiResponse);

                    return enumData.EnumItems;
                }
                else
                {
                    string errorResponse = await response.Content.ReadAsStringAsync();
                    LogException(errorResponse, response);
                    throw new HttpResponseException(response);
                }
            }
        }

        /// <summary>
        /// Update a task on the Asana end point
        /// </summary>
        /// <parms>
        /// string update json containing details of custom field and new custom value
        /// string task id
        /// </parms>
        /// <returns>bool</returns>
        public async Task<bool> UpdateTaskAsync(string update, string taskId)
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + _configSettings.AccessToken);
            var content = new StringContent(update, Encoding.UTF8, "application/json");

            using var response = await httpClient.PutAsync(_configSettings.BaseUrl + "/tasks/" + taskId, content);
            if (response.IsSuccessStatusCode)
            {
                _ = await response.Content.ReadAsStringAsync();
                return true;
            }
            else
            {
                string errorResponse = await response.Content.ReadAsStringAsync();
                LogException(errorResponse, response);
                return false;
            }
        }

        /// <summary>
        /// Get a single task from the Asana end point
        /// </summary>
        /// <parms>
        /// string task id
        /// </parms>
        /// <returns>Returns a Task</returns>
        public async Task<TaskItem> GetTaskAsync(string taskId)
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + _configSettings.AccessToken);
            using (var response = await httpClient.GetAsync(_configSettings.BaseUrl + "/tasks/" + taskId + "?"))
            {
                if (response.IsSuccessStatusCode)
                {
                    string apiResponse = await response.Content.ReadAsStringAsync();
                    TaskItem taskData = JsonConvert.DeserializeObject<TaskItem>(apiResponse);

                    return taskData;
                }
                else
                {
                    string errorResponse = await response.Content.ReadAsStringAsync();
                    LogException(errorResponse, response);
                    throw new HttpResponseException(response);
                }
            }
        }

        public async Task<Data<DataItem>> GetTeamProjectsAsync(string teamId)
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + _configSettings.AccessToken);
            using (var response = await httpClient.GetAsync(_configSettings.BaseUrl + "/teams/" + teamId + "/projects?archived=false"))
            {
                if (response.IsSuccessStatusCode)
                {
                    string apiResponse = await response.Content.ReadAsStringAsync();
                    Data<DataItem> TeamProjects = JsonConvert.DeserializeObject<Data<DataItem>>(apiResponse);
                    return TeamProjects;
                }
                else
                {
                    string errorResponse = await response.Content.ReadAsStringAsync();
                    LogException(errorResponse, response);
                    throw new HttpResponseException(response);
                }
            }
        }


        public async Task<Data<DataItem>> GetMultipleTasksAsync(string projId, string completedSince, string nextPage="")
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("Authorization", "Bearer " + _configSettings.AccessToken);

            var requestUrl = _configSettings.BaseUrl + "/tasks?project=" + projId + "&completed_since=" + completedSince + "&limit=100";

            if (!string.IsNullOrEmpty(nextPage)) requestUrl = requestUrl + "&offset=" + nextPage;

            using (var response = await httpClient.GetAsync(requestUrl))
            {
                if (response.IsSuccessStatusCode)
                {
                    string apiResponse = await response.Content.ReadAsStringAsync();
                    Data<DataItem> TeamProjects = JsonConvert.DeserializeObject<Data<DataItem>>(apiResponse);
                    return TeamProjects;
                }
                else
                {
                    string errorResponse = await response.Content.ReadAsStringAsync();
                    LogException(errorResponse, response);
                    throw new HttpResponseException(response);
                }
            }
        }

        private void LogException(string errorResponse, HttpResponseMessage response)
        {
            var error = JsonConvert.DeserializeObject<Error>(errorResponse);
            _logger.LogError(response.RequestMessage.RequestUri + " returned " + response.ReasonPhrase + ". Message: " + error.Message.FirstOrDefault()?.Message);
        }
    }
}
