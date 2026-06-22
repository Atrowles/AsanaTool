using AsanaInterface.Config;
using AsanaInterface.Interfaces;
using AsanaInterface.Models;
using AsanaTableStorage.Interfaces;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using AsanaEntities;
using Microsoft.Extensions.Logging;
using System.Threading;

namespace AsanaInterface.Services
{
    public class AsanaService : IAsanaService
    {
        #region enums
        enum UpdateType
        {
            Project = 1,
            Task = 2,
            Sprint = 3,
            AsanaId = 4,
            AsanaIdUpdate = 5
        }

        enum ReturnType
        {
            Gid = 1,
            Name = 2
        }
        #endregion

        private readonly IAsanaBase _asanaBase;
        private readonly ConfigSettings _configSettings;
        private readonly List<string> _ignoreList;
        private readonly List<string> _sprintColours;
        private readonly List<string> _teamIds;
        private readonly List<string> _allowedSections;
        private readonly ITableStorageRepository _tableStorageRepository;
        private readonly ILogger<AsanaService> _logger;
        private string _startTime;
        private int? _rowsCorrected, _rowsAdded, _tasksScanned;

        public AsanaService(IAsanaBase asanaBase,
            ITableStorageRepository tableStorageRepository,
            IOptions<ConfigSettings> configSettings,
            ILogger<AsanaService> log)
        {
            _tableStorageRepository = tableStorageRepository;
            _asanaBase = asanaBase;
            _configSettings = configSettings.Value;
            _ignoreList = JsonConvert.DeserializeObject<List<string>>(_configSettings.IgnoreList);
            _sprintColours = JsonConvert.DeserializeObject<List<string> > (_configSettings.SprintColours);
            _allowedSections = JsonConvert.DeserializeObject<List<string>>(_configSettings.AllowedSections);
            _teamIds = JsonConvert.DeserializeObject<List<string>>(_configSettings.WebTeamIds);
            _logger = log;
        }

        /// <summary>
        /// Get the sections linked to a given project
        /// </summary>
        /// <parms>
        /// string project id
        /// </parms>
        /// <returns>List of sections</returns>
        private List<DataItem> GetAsanaProjectSections(string projectId)
        {
            var sections = _asanaBase.GetProjectSectionsAsync(projectId).GetAwaiter().GetResult();

            return sections.DataItems;
        }

        /// <summary>
        /// The Asana API has different colours used between projects and custom fields, 
        /// see https://forum.asana.com/t/color-codes-in-api/23716/4
        /// </summary>
        /// <parms>
        /// The colour to match
        /// </parms>
        /// <returns>The associated colour from the Custom Fields API</returns>
        private string MatchCustomFieldColour(string colour)
        {
            //set a default colour just in case we cant find a match
            string matchedColour= _configSettings.DefaultColour; 

            switch (colour)
            {
                case "dark-red":
                    matchedColour= "red";
                    break;
                case "dark-orange":
                    matchedColour = "orange";
                    break;
                case "light-orange":
                    matchedColour = "yellow-orange";
                    break;
                case "dark-brown":
                    matchedColour = "yellow";
                    break;
                case "light-green":
                    matchedColour = "yellow-green";
                    break;
                case "dark-green":
                    matchedColour = "green";
                    break;
                case "light-teal":
                    matchedColour = "blue-green";
                    break;
                case "dark-teal":
                    matchedColour = "aqua";
                    break;
                case "light-blue":
                    matchedColour = "blue";
                    break;
                case "dark-purple":
                    matchedColour = "indigo";
                    break;
                case "light-purple":
                    matchedColour = "purple";
                    break;
                case "light-pink":
                    matchedColour = "magenta";
                    break;
                case "dark-pink":
                    matchedColour = "hot-pink";
                    break;
                case "light-red":
                    matchedColour = "pink";
                    break;
                case "light-warm-gray":
                    matchedColour = "cool-gray";
                    break;
            }
            return matchedColour;
        }

        /// <summary>
        /// Add any missing projects to our Custom Field
        /// </summary>
        /// <parms>
        /// The project to search for and the Custom Field Id
        /// </parms>
        /// <returns>The added project</returns>
        private string AddNewProject(Project project, string customFieldId)
        {
            Project p = _asanaBase.GetProjectAsync(project.Id).GetAwaiter().GetResult();
  
            //is the team member portal, if so add it to the front of the project name         
            Data<DataItem> members = _asanaBase.GetMemberPortalTeamAsync().GetAwaiter().GetResult();
            var m = members.DataItems.FirstOrDefault(x => x.Id.Contains(project.Id));
            if (m != null) project.Name = _configSettings.PortalName + project.Name;

            CustomFieldUpdateData newProject = new CustomFieldUpdateData
            {
                CustomField = new CustomFieldUpdateItem
                {
                    Color = MatchCustomFieldColour(p.Color),
                    Enabled = true,
                    Name = project.Name
                }
            };

            var result = _asanaBase.UpdateCustomFieldAsync(customFieldId, newProject).GetAwaiter().GetResult();
            if (result) return project.Name;
            
            return null;
        }

        /// <summary>
        /// Add any missing sprints to our Custom Field
        /// </summary>
        /// <parms>
        /// The sprint to search for and the Custom Field Id
        /// </parms>
        /// <returns>The added sprint</returns>
        private string AddNewSprint(Membership membership,string customFieldId )
        {
            CustomFieldUpdateData newSprint = new CustomFieldUpdateData
            {
                CustomField = new CustomFieldUpdateItem()
            };

            //set the colour as a random from our array
            Random rnd = new Random();
            int colourIndex = rnd.Next(0, 13);
          
            newSprint.CustomField.Color = _sprintColours[colourIndex];
            newSprint.CustomField.Enabled = true;
            newSprint.CustomField.Name = membership.Section.Name;

            var result = _asanaBase.UpdateCustomFieldAsync(customFieldId, newSprint).GetAwaiter().GetResult();
            if (result) return membership.Section.Name;

            return null;
        }

        /// <summary>
        /// Create the update object based of the custom field type
        /// </summary>
        /// <parms>
        /// Custom Field
        /// Memberships
        /// Update Type
        /// </parms>
        /// <returns>Update item</returns>
        private UpdateDTO CreateUpdateDTO(string taskId, CustomField customItem, UpdateType type, Membership membershipItem = null)
        {
            UpdateDTO updateItem = new UpdateDTO { Gid = customItem.Id, FieldType = type.ToString(), TaskId = taskId };

            switch (type)
            {
                case UpdateType.Project:
                    if (membershipItem != null) updateItem.NewValue = FindCustomEnumValue(customItem.Id, membershipItem.Project.Name, ReturnType.Gid);
                    break;
                case UpdateType.Task:
                    if (membershipItem != null) updateItem.NewValue = FindCustomEnumValue(customItem.Id, membershipItem.Section.Name, ReturnType.Gid);
                    break;
                case UpdateType.Sprint:
                    if (membershipItem != null) updateItem.NewValue = FindCustomEnumValue(customItem.Id, membershipItem.Section.Name, ReturnType.Gid);
                    break;
                case UpdateType.AsanaId:
                    var asanaId = _tableStorageRepository.GetLatestAsanaTicket();
                    if (asanaId == null)
                    {
                        updateItem.NewValue = null;
                        break;
                    }
                    updateItem.NewValue = $"AID{asanaId:D6}";
                    AsanaTableEntity entity = new AsanaTableEntity
                    {
                        RowKey = taskId,
                        AsanaId = Int32.Parse(updateItem.NewValue.Remove(0, 3))
                    };
                    if (!_tableStorageRepository.AddAsanaTicket(entity))
                    {
                        _logger.LogDebug("Failed to add Asana Id to table for {customField} in task {task}", updateItem.Gid, updateItem.TaskId);
                        updateItem.NewValue = null;
                    }
                    break;
                case UpdateType.AsanaIdUpdate:
                    AsanaTableEntity updateEntity = _tableStorageRepository.GetAsanaIdForTaskId(updateItem.TaskId);
                    if (updateEntity != null)
                    {
                        if ($"AID{updateEntity.AsanaId:D6}" != customItem.DisplayValue)
                        {
                            //if the id has been changed from the value stored in the azure table set it back
                            updateItem.NewValue = $"AID{updateEntity.AsanaId:D6}";
                        }
                    }
                    else
                    {
                        _logger.LogDebug("Failed to retrieve Asana Id for task {task}", updateItem.TaskId);
                        updateItem.NewValue = null;
                    }
                    break;
            }
            if (updateItem.NewValue != null) _logger.LogDebug("Created DTO for task ({task})", updateItem.TaskId);
            return updateItem;
        }

        /// <summary>
        /// Check of the parent project has the expected sections to allow us to update the task
        /// </summary>
        /// <parms>
        /// string parent project id
        /// </parms>
        /// <returns>bool</returns>
        private bool CanUpdateSections(string parentId)
        {
            List<DataItem> sections = GetAsanaProjectSections(parentId);

            var results = (from s in sections
                           join a in _allowedSections
                           on s.Name.ToString() equals a
                           select new DataItem()
                           {
                               Name = s.Name
                           }
                          );

            if (results.Any()) return true;

            _logger.LogDebug("Skipping project id ({project}) as it does not contain the allowed sections", parentId);
            return false;
        }

        /// <summary>
        /// Get the Enums linked to a given Custom Field
        /// </summary>
        /// <parms>
        /// string custom field id
        /// </parms>
        /// <returns>Enum options</returns>
        private string FindCustomEnumValue(string customFieldId, string valToFind, ReturnType returnType)
        {
            List<EnumValue> values = GetCustomFieldOptions(customFieldId);

            if (String.IsNullOrEmpty(valToFind)) return null;

            foreach (var val in values)
            {
                if (val.Name == valToFind || val.Name == _configSettings.PortalName + valToFind)
                {
                    var returnVal = returnType == ReturnType.Gid ? val.Id : val.Name;
                    return returnVal;
                }
            }

            return null;
        }

        /// <summary>
        /// Get the options/enums linked to a given custom field
        /// </summary>
        /// <parms>
        /// string custom field id
        /// </parms>
        /// <returns>Enum/options</returns>
        private List<EnumValue> GetCustomFieldOptions(string customFieldId)
        {
            var customField = _asanaBase.GetCustomFieldEnumsAsync(customFieldId).GetAwaiter().GetResult();

            return customField.Options;
        }

        /// <summary>
        /// Gets a list of all tasks fro a project
        /// </summary>
        /// <parms>
        /// A project id
        /// </parms>
        /// <returns>List of DataItems</returns>

        private Data<DataItem> GetTasksByProject(string projId)
        {
            DateTime completedSince = DateTime.Now;
            completedSince = completedSince.AddDays(-1);

            Data<DataItem> projectTasks = _asanaBase.GetMultipleTasksAsync(projId,completedSince.ToString("yyyy-MM-dd")).GetAwaiter().GetResult();

            var nextPageExists = projectTasks.NextPageItem?.Offset;
            //get next batch if nextPage is populated
            while (!string.IsNullOrEmpty(nextPageExists))
            {
                Data<DataItem> nextPage = _asanaBase.GetMultipleTasksAsync(projId, completedSince.ToString("yyyy-MM-dd"), nextPageExists).GetAwaiter().GetResult();

                projectTasks.DataItems.AddRange(nextPage.DataItems);
                nextPageExists = nextPage.NextPageItem?.Offset;
            }
            _logger.LogDebug("Found({projects}) tasks to process in total", projectTasks.DataItems.Count.ToString());
            return projectTasks;
        }

        /// <summary>
        /// Gets a list of all web team projects
        /// </summary>
        /// <parms>
        /// A list of all updates to be applied to Asana 
        /// </parms>
        /// <returns>List of DataItems</returns>
        private Data<DataItem> GetWebTeamProjects()
        {
            Data<DataItem> projects = new Data<DataItem>
            {
                DataItems = new List<DataItem>()
            };

            foreach (var team in _teamIds)
            {
                Data<DataItem> p = _asanaBase.GetTeamProjectsAsync(team).GetAwaiter().GetResult();
                projects.DataItems.AddRange(p.DataItems);
            }

            return projects;
        }

        /// <summary>
        /// Get the team Web Team Sprint
        /// </summary>
        /// <parms>
        /// </parms>
        /// <returns>Details of the Web Team Spint team</returns>
        public Data<DataItem> GetAsanaSprintTeam()
        {
            return _asanaBase.GetSprintTeamAsync().GetAwaiter().GetResult();
        }

        /// <summary>
        /// Gets a list of all AsanaID Custom fields to update and update storage table
        /// </summary>
        /// <returns>List of any update errors</returns>

        public List<UpdateDTO> GetAsanaIDsForUpdate()
        {
            Data<DataItem> p = this.GetWebTeamProjects();
            List<UpdateDTO> asanaIdUpdates = new List<UpdateDTO>();
            List<string> updatedTasks = new List<string>();

            _rowsAdded = 0;
            _rowsCorrected = 0;
            _tasksScanned = 0;
            _startTime = "";

            _startTime = DateTime.Now.ToString();

            foreach (var prjItem in p.DataItems)
            {
                if (_ignoreList.Contains(prjItem.Name)) continue;
                var projectTasks = this.GetTasksByProject(prjItem.Id);
                var tasks = projectTasks.DataItems.Distinct().OrderBy(x => x.Id);

                tasks = projectTasks.DataItems
                    .Where(x =>

                        x.Id.ToString() == "1204935634009301").OrderBy(x => x.Id);

                _tasksScanned = _tasksScanned + tasks.Count();

                foreach (var task in tasks)
                {
                    //make sure the task has not already been updated
                    if (updatedTasks.Any(x => x == task.Id)) continue;

                    TaskItem t = _asanaBase.GetTaskAsync(task.Id).GetAwaiter().GetResult();
                    if (t.TaskData.Completed) continue;
                    //check if the task has the AsanaId custom field
                    List < CustomField > customFields = t.TaskData.CustomFields.ToList();
                    CustomField customTicketId = customFields.FirstOrDefault(x => x.Name.Contains(_configSettings.AsanaIdCustomField));
                    
                    if (customTicketId != null)
                    {
                        //get next number and update
                        if (String.IsNullOrEmpty(customTicketId.DisplayValue))
                        {
                            var updateItem = CreateUpdateDTO(task.Id, customTicketId, UpdateType.AsanaId);
                            if (updateItem.NewValue != null)
                            {
                                asanaIdUpdates.Add(updateItem);
                                _rowsAdded++;
                            }
                            else
                            {
                                _logger.LogWarning("Failed to create Asana Id for task {task} query returned null", task.Name);
                            }
                        }
                        else
                        {
                            //if the id has been changed from the value stored in the azure table set it back
                            var updateItem = CreateUpdateDTO(task.Id, customTicketId, UpdateType.AsanaIdUpdate);

                            if (updateItem.NewValue != null)
                            {
                                asanaIdUpdates.Add(updateItem);
                                _rowsCorrected++;
                            }
                        }
                    }
                    updatedTasks.Add(task.Id);
                }
            }
            
            return asanaIdUpdates;
        }

        /// <summary>
        /// Build the update List by iterating through tasks by project and checking for changes. 
        /// </summary>
        /// <parms>
        /// List of projects
        /// </parms>
        /// <returns>List of tasks to be updated</returns>
        public List<UpdateDTO> GetAsanaTasksForUpdate(List<Project> projects)
        {
            List<UpdateDTO> asanaUpdates = new List<UpdateDTO>();
            List<string> processed = new List<string>();
            IEnumerable<DataItem> tasks;

            foreach (var prjItem in projects)
            {
                var projectTasks = this.GetTasksByProject(prjItem.Id);

                //filter on my task for now, this is for debugging!!!!!!!!!!!!!!!!!!!!!!!!!!
#if DEBUG
                tasks = projectTasks.DataItems.Distinct()
                     .Where(x =>
                         x.Id.ToString() == "1204935634009301"
                     ).OrderBy(x => x.Id);
#else
                tasks = projectTasks.DataItems.Distinct().OrderBy(x=> x.Id);
#endif

                if (projectTasks.DataItems.Any())
                {
                    foreach (var task in tasks)
                    {
                        //make sure the task has not already been updated
                        if (processed.Any(x => x == task.Id)) continue;

                        TaskItem t = _asanaBase.GetTaskAsync(task.Id).GetAwaiter().GetResult();
                        if (t.TaskData.Completed) continue;
                        _logger.LogDebug("Processing task ({task})", task.Name);

                        //get the values for the custom fields of project and sprint status
                        List<CustomField> customFields = t.TaskData.CustomFields.ToList();
                        List<Membership> membershipFields = t.TaskData.Memberships.ToList();

                        //get the details for each type of custom field
                        CustomField customProject = customFields.FirstOrDefault(x => x.Name.Contains(_configSettings.ProjectCustomField));
                        CustomField customSprint = customFields.FirstOrDefault(x => x.Name.Contains(_configSettings.SprintCustomField));
                        CustomField customTaskType = customFields.FirstOrDefault(x => x.Name.Contains(_configSettings.TaskCustomField));

                        //check that the current project has the custom fields set up, if not skip to next project
                        if (customProject == null || customSprint == null || customTaskType == null ) continue;
                       
                        var currentMembership = membershipFields.FirstOrDefault(x => x.Project.Id == prjItem.Id);
                        //get the parent membership details
                        var parentMembership = membershipFields.FirstOrDefault(x => !x.Project.Name.Contains(_configSettings.SprintName));
                        if (membershipFields.Count(x => !x.Project.Name.Contains(_configSettings.SprintName)) > 1)
                        {
                            _logger.LogWarning(
                                "More than one parent project found for task {task}. Using first project {project}.", task.Name, parentMembership?.Project.Name);
                        }

                        //look up the values and names for each of our types   
                        string customSprintsValue = customSprint.EnumValue == null ? "" : customSprint.EnumValue.Name;
                        string customSprintsName = FindCustomEnumValue(customSprint.Id, currentMembership?.Section.Name, ReturnType.Name);

                        if (string.IsNullOrEmpty(customSprintsName))
                        {
                           customSprintsName = AddNewSprint(currentMembership, customSprint.Id);
                        }

                        UpdateDTO updateItem;
                        if (parentMembership != null)
                        { 
                            string customProjectValue = customProject.EnumValue == null ? "" : customProject.EnumValue.Name;
                            string parentProjectName = FindCustomEnumValue(customProject.Id, parentMembership.Project.Name, ReturnType.Name);

                            if (string.IsNullOrEmpty(parentProjectName))
                            {
                                //check if the project name is in our ignore lost
                                if (!_ignoreList.Contains(parentMembership.Project.Name))
                                {
                                    parentProjectName = AddNewProject(parentMembership.Project, customProject.Id);
                                }
                            }
                            string customTaskTypeValue = customTaskType.EnumValue == null ? "" : customTaskType.EnumValue.Name;
                            string parentTaskTypeName = FindCustomEnumValue(customTaskType.Id, parentMembership.Section.Name, ReturnType.Name);

                            //set the update for the project
                            if (customProjectValue != parentProjectName)
                            {
                                updateItem = CreateUpdateDTO(task.Id, customProject, UpdateType.Project, parentMembership);
                                if (updateItem.NewValue != null)
                                {
                                    asanaUpdates.Add(updateItem);
                                }
                                else
                                {
                                    _logger.LogWarning("Failed to create Project object for task {task}", task.Name);
                                }
                            }

                            //check if we can update the parent project
                            if (CanUpdateSections(parentMembership.Project.Id))
                            {
                                //set the update for the TaskType
                                if (customTaskTypeValue != parentTaskTypeName)
                                {
                                    updateItem = CreateUpdateDTO(task.Id, customTaskType,  UpdateType.Task, parentMembership);
                                    if (updateItem.NewValue != null)
                                    {
                                        asanaUpdates.Add(updateItem);
                                    }
                                    else
                                    {
                                        _logger.LogWarning("Failed to create Task object for task {task}", task.Name);
                                    }
                                }
                            }
                            else
                            {
                                //set the custom field to null
                                UpdateDTO blankUdateItem = new UpdateDTO { Gid = customTaskType.Id, FieldType = UpdateType.Task.ToString(), TaskId = task.Id, NewValue = null};
                                asanaUpdates.Add(blankUdateItem);
                            }
                        }
                        //set the update for the sprint status
                        if (customSprintsValue != customSprintsName)
                        {
                            updateItem = CreateUpdateDTO(task.Id, customSprint, UpdateType.Sprint, currentMembership);
                            if (updateItem.NewValue != null)
                            {
                                asanaUpdates.Add(updateItem);
                            }
                            else
                            {
                                _logger.LogWarning("Failed to create Sprint object for task {task}", task.Name);
                            }
                        }
                        //keep track of tasks that have already been processed
                        processed.Add(task.Id);
                    }
                }
            }
            return asanaUpdates;
        }

        /// <summary>
        /// Get the projects linked to the Web Team Sprints team
        /// </summary>
        /// <parms>
        /// Team Data
        /// </parms>
        /// <returns>List of projects</returns>
        public List<Project> GetAsanaProjects(Data<DataItem> teamData)
        {
            List<Project> projects = new List<Project>();

            foreach (var teamItem in teamData.DataItems)
            {
                var p = _asanaBase.GetProjectAsync(teamItem.Id).GetAwaiter().GetResult();
                projects.Add(p);
            }

            //order the project list by date and remove planning project
            projects = projects.Where(x => !_ignoreList.Contains(x.Name)).OrderByDescending(c => c.CreatedAt).ToList();

            _logger.LogDebug("Found({projects}) projects to process", projects.Count.ToString());
            return projects;
        }

        /// <summary>
        /// Update the given list of Task updates
        /// </summary>
        /// <parms>
        /// A list of all updates to be applied to Asana 
        /// </parms>
        /// <returns>List of any update errors</returns>
        public List<string> UpdateAsanaTasks(List<UpdateDTO> updates)
        {
            List<string> errors = new List<string>();
     
            foreach (var update in updates)
            {                    
                    //build the json for the update
                    string updateJson = "{\"data\": {\"custom_fields\": {\"" + update.Gid + "\": \"" + update.NewValue +
                                        "\"}}}";
                    if (!_asanaBase.UpdateTaskAsync(updateJson, update.TaskId).GetAwaiter().GetResult())
                    {
                        errors.Add("Error updating " + UpdateType.Project.ToString() + " (" + update.Gid +
                                   ") Custom field for Task " + update.TaskId);
                    }
                    else
                    {
                        _logger.LogDebug("Successfully updated field {customField} in task {task}", update.Gid, update.TaskId);
                    }
                    Thread.Sleep(2000);
            }

            TimeSpan timeDiff = DateTime.Now - DateTime.Parse(_startTime);

            var runTime = timeDiff.Hours.ToString("00") + ":" + timeDiff.Minutes.ToString("00") + ":" + timeDiff.Seconds.ToString("00");

            AsanaIdLogEntity logTableEntry = new AsanaIdLogEntity()
            {
                StartTime = _startTime,
                EndTime = DateTime.Now.ToString(),
                TotalErrors = errors.Count,
                TotalProcessed = updates.Count,
                TotalCorrected = _rowsCorrected,
                TotalNewIds = _rowsAdded,
                TasksScanned = _tasksScanned,
                RunTime = runTime
            };
            
            _tableStorageRepository.AddOrUpdateLogEntry(logTableEntry);

            return errors;
        }
    }
}
