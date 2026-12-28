using CrmApp.Models;

namespace CrmApp.Services;

public interface ICrmClient
{
    Task<List<Client>> SearchClientsAsync(string? q);
    Task<Client?> GetClientAsync(int id);
    Task<Client> AddClientAsync(Client m);
    Task<Client> UpdateClientAsync(int id, Client m);
    Task DeleteClientAsync(int id);
    Task<CrmClient.DashboardStats> StatsAsync();

    Task<List<Contact>> ContactsForClientAsync(int clientId);
    Task<Contact?> GetContactAsync(int id);
    Task<Contact?> AddContactAsync(Contact m);
    Task<Contact> UpdateContactAsync(int id, Contact m);
    Task DeleteContactAsync(int id);

    Task<List<Opportunity>> GetOpportunitiesAsync();
    Task<List<CrmClient.StageTotal>> OpportunityTotalsAsync();
    Task<List<Opportunity>> OpportunitiesForClientAsync(int clientId);
    Task<Opportunity?> GetOpportunityAsync(int id);
    Task<Opportunity?> AddOpportunityAsync(Opportunity m);
    Task<Opportunity> UpdateOpportunityAsync(int id, Opportunity m);
    Task MoveOpportunityAsync(int id, string stage);

    Task<List<Activity>> OpenActivitiesAsync(int? userId);
    Task<List<Activity>> ActivitiesForClientAsync(int clientId);
    Task<Activity?> GetActivityAsync(int id);
    Task<Activity?> AddActivityAsync(Activity m);
    Task<Activity> UpdateActivityAsync(int id, Activity m);
    Task CompleteActivityAsync(int id);
    Task<List<Activity>> DoneActivitiesAsync();
    Task<List<TaskComment>> CommentsAsync(int activityId);
    Task AddCommentAsync(int activityId, string body);
}
