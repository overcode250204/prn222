using JirHub.Entities.NguyenLPK.Models;
using JirHub.Repositories.NguyenLPK;
using JirHub.Repositories.NguyenLPK.implements;
using Octokit;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace JirHub.Services.NguyenLPK.implements
{
    public class GithubService : IGithubService
    {
        private readonly GithubRepositoryNguyenLPK _gitHubRepository;
        private readonly GithubPrRepository _gitHubPrRepository;
        private readonly ProjectRepoRepositoryNguyenLPK _projectRepoRepository;
        private readonly GithubPrReviewRepository _githubPrReviewRepository;
        
        public GithubService() 
        {
            _gitHubRepository = new GithubRepositoryNguyenLPK();
            _projectRepoRepository = new ProjectRepoRepositoryNguyenLPK();
            _gitHubPrRepository = new GithubPrRepository();
            _githubPrReviewRepository = new GithubPrReviewRepository();
        }

        public Task<List<GithubCommitsNguyenLpk>> SearchCommitsAsync()
        {
            throw new NotImplementedException();
        }

        public async Task<bool> SyncCommitsForRepo(int repoId, string githubToken)
        {
            bool result = false;
            try
            {
                ProjectReposNguyenLpk repo = await _gitHubRepository.GetProjectRepoByIdAsync(repoId);

                if (repo == null)
                {
                    result = false;
                    return result;
                }

                var groupMembers = await _projectRepoRepository.GetGroupMembersByGroupIdAsync(repo.GroupId);

                var existingHashes = await _gitHubRepository.GetExistingCommitHashesAsync(repoId);

                GitHubClient client = new GitHubClient(new ProductHeaderValue("JirHub"));

                client.Credentials = new Credentials(githubToken);

                string[] segments = repo.RepoUrl.TrimEnd('/').Split('/');
                string owner = segments[segments.Length - 2];
                string name = segments[segments.Length - 1];

                var allCommits = await client.Repository.Commit.GetAll(owner, name);

                foreach (var commit in allCommits)
                {
                    if (existingHashes.Contains(commit.Sha))
                    {
                        continue;
                    }
                    try
                    {
                        var fullCommit = await client.Repository.Commit.Get(owner, name, commit.Sha);

                        var commitEntity = ProcessCommitData(fullCommit, repoId, groupMembers);

                        await _gitHubRepository.AddCommitAsync(commitEntity);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Lỗi commit {commit.Sha}: {ex.Message}");
                        result = false;
                    }
            }

                await _gitHubRepository.SaveAsync();
                result = true;


            }
            catch (Exception ex)
            {
                Console.WriteLine($"Lỗi: {ex}");
                result = false;
            }
            

            return result;
            
        }

        public async Task<bool> SyncPullRequestsForRepo(int repoId, string githubToken)
        {
            bool result = false;
            try
            {
                var repo = await _gitHubRepository.GetProjectRepoByIdAsync(repoId);
                if (repo == null)
                {
                    result = false;
                    return result;
                }

                var groupMembers = await _projectRepoRepository.GetGroupMembersByGroupIdAsync(repo.RepoId);

                var client = new GitHubClient(new ProductHeaderValue("JirHub"));

                client.Credentials = new Credentials(githubToken);

                string[] segments = repo.RepoUrl.TrimEnd('/').Split('/');
                string owner = segments[segments.Length - 2];
                string name = segments[segments.Length - 1];

                var prRequest = new PullRequestRequest
                {
                    State = ItemStateFilter.All
                };

                var allPullrequests = await client.PullRequest.GetAllForRepository(owner, name, prRequest);


                foreach (var pullRequest in allPullrequests)
                {
                    var existingPr = await _gitHubPrRepository.GetPullRequestByNumberAsync(repoId, pullRequest.Number);

                    int? authorId = null;
                    if (pullRequest.User != null)
                    {
                        var member = groupMembers.FirstOrDefault(m => m.GithubUsername == pullRequest.User.Login);

                        if (member != null) 
                        {
                            authorId = member.MemberId;
                        }

                        string issueKey = null;

                        if (!string.IsNullOrEmpty(pullRequest.Title))
                        {
                            var match = Regex.Match(pullRequest.Title, @"[A-Z]+-\d+");
                            if (match.Success) issueKey = match.Value;
                        }

                        GithubPullRequestsNguyenLpk prEntity;

                        if (existingPr == null)
                        {
                            prEntity = new GithubPullRequestsNguyenLpk
                            {
                                RepoId = repoId,
                                PrNumber = pullRequest.Number,
                                Title = pullRequest.Title,
                                State = pullRequest.State.StringValue,
                                IsMerged = pullRequest.MergedAt.HasValue,
                                AuthorGithubUsername = pullRequest.User?.Login,
                                MappedMemberId = authorId,
                                CreatedAt = pullRequest.CreatedAt.DateTime,
                                MergedAt = pullRequest.MergedAt?.DateTime,
                                ClosedAt = pullRequest.ClosedAt?.DateTime,
                                LinkedIssueKey = issueKey,
                              
                            };
                            await _gitHubPrRepository.AddPullRequestAsync(prEntity);
                            await _gitHubRepository.SaveAsync();
                        } else
                        {
                            prEntity = existingPr;
                            prEntity.State = pullRequest.State.StringValue;
                            prEntity.IsMerged = pullRequest.MergedAt.HasValue;
                            prEntity.MergedAt = pullRequest.MergedAt?.DateTime;
                            prEntity.ClosedAt = pullRequest.ClosedAt?.DateTime;
                            await _gitHubPrRepository.UpdatePullRequestAsync(prEntity);
                        }
                        var reviewsApi = await client.PullRequest.Review.GetAll(owner, name, pullRequest.Number);
                        var reviewsToAdd = new List<GithubPrReviewsNguyenLpk>();

                        foreach (var rev in reviewsApi)
                        {
                           
                            int? reviewerId = null;
                            if (rev.User != null)
                            {
                                var rMember = groupMembers.FirstOrDefault(m => m.GithubUsername == rev.User.Login);
                                if (rMember != null) reviewerId = rMember.MemberId;
                            }

                            if (existingPr != null && existingPr.GithubPrReviewsNguyenLpks.Any(r => r.ReviewerUsername == rev.User.Login && r.State == rev.State.StringValue))
                            {
                                continue; 
                            }

                            reviewsToAdd.Add(new GithubPrReviewsNguyenLpk
                            {
                                PrId = prEntity.PrId,
                                ReviewerUsername = rev.User.Login,
                                MappedReviewerId = reviewerId,
                                State = rev.State.StringValue, 
                                SubmittedAt = rev.SubmittedAt.DateTime
                            });
                        }

                        if (reviewsToAdd.Any())
                        {
                            await _githubPrReviewRepository.AddPrReviewsAsync(reviewsToAdd);
                        }
                    }
                    await _gitHubPrRepository.SaveAsync();
                    result = true;

                }



            } 
            catch (Exception ex)
            {
                Console.WriteLine($"Error Syncing PRs: {ex}");
                result = false;
                return result;
            }
            return result;
        }

        private GithubCommitsNguyenLpk ProcessCommitData(GitHubCommit commit, int repoId, List<GroupMember> members)
        {
            string authorLogin = commit.Author?.Login;
            int? mappedMemberId = null;

            if (!string.IsNullOrEmpty(authorLogin))
            {
                var member = members.FirstOrDefault(m => m.GithubUsername == authorLogin);
                if (member != null) mappedMemberId = member.MemberId;
            }

            string issueKey = null;
            if (!string.IsNullOrEmpty(commit.Commit.Message))
            {
                var match = Regex.Match(commit.Commit.Message, @"[A-Z]+-\d+");
                if (match.Success) issueKey = match.Value;
            }

            return new GithubCommitsNguyenLpk
            {
                RepoId = repoId,
                CommitHash = commit.Sha,
                Message = commit.Commit.Message,
                AuthorGithubUsername = authorLogin ?? "Unknown",
                CommittedDate = commit.Commit.Author.Date.DateTime,
                MappedMemberId = mappedMemberId,
                LinkedIssueKey = issueKey,
                Additions = commit.Stats.Additions,
                Deletions = commit.Stats.Deletions
            };
        }
    }
}
