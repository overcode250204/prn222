using JirHub.Entities.NguyenLPK.Models;
using JirHub.Repositories.NguyenLPK;
using JirHub.Repositories.NguyenLPK.implements;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JirHub.Services.NguyenLPK.implements
{
    public class ProjectRepoService : IProjectRepoService
    {
        private readonly ProjectRepoRepositoryNguyenLPK _projectRepoRepository;


        public ProjectRepoService() { _projectRepoRepository ??= new ProjectRepoRepositoryNguyenLPK(); }

        public async Task CreateProjectRepo()
        {
            await _projectRepoRepository.CreateAsync();
        }

        public async Task<bool> DeleteProjectRepoAsync(int repoId)
        {
            return await _projectRepoRepository.DeleteProjectRepo(repoId);
        }

        public async Task<List<GithubCommitsNguyenLpk>> GetCommitsByRepoId(int repoId)
        {
            return await _projectRepoRepository.GetCommitsByRepoId(repoId);
        }

        public async Task<List<ProjectReposNguyenLpk>> GetProjectRepoByGroupId(int groupId)
        {
            return await _projectRepoRepository.GetProjectRepoByGroupId(groupId);
        }

        public async Task<ProjectReposNguyenLpk> GetProjectRepoById(int repoId)
        {
            return await _projectRepoRepository.GetProjectRepoById(repoId);
        }

        public async Task<List<GithubPullRequestsNguyenLpk>> GetPrsByRepoId(int repoId)
        {
            return await _projectRepoRepository.GetPrsByRepoId(repoId);
        }

        public Task<List<ProjectReposNguyenLpk>> SearchProjectRepo(string nameRepo, string repoType, bool isActive, string gitHubName)
        {
            throw new NotImplementedException();
        }

        public async Task<int> UpdateProjectRepoAsync(ProjectReposNguyenLpk entity)
        {
            return await _projectRepoRepository.UpdateAsync(entity);
        }
    }
}
