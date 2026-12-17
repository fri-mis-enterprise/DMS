using Document_Management.Data;
using Document_Management.Dtos;
using Document_Management.Models;
using Document_Management.Utility.Helper;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Document_Management.Service
{
    public interface IDmsQueryService
    {
        Task<List<string>> GetAccessibleCompaniesAsync(CancellationToken cancellationToken);
        Task<List<string>> GetYearsAsync(string company, CancellationToken cancellationToken);
        Task<List<string>> GetAccessibleDepartmentsAsync(string company, string year, CancellationToken cancellationToken);
        Task<List<CategoryDto>> GetCategoriesAsync(string company, string year, string department, CancellationToken cancellationToken);
        Task<List<string>> GetSubCategoriesAsync(string company, string year, string department, string category, CancellationToken cancellationToken);
        Task<Dictionary<string, int>> GetFolderFileCountsAsync(string? company, string? year, string? department, string? category, CancellationToken cancellationToken);
        Task<List<FileDocument>> GetFilesAsync(string company, string year, string department, string category, string? subCategory, string? fileName, CancellationToken cancellationToken);
        Task<HomeDashboardViewModel> GetDashboardStatisticsAsync(CancellationToken cancellationToken);
        Task<DataTableResult<UploadedFilesViewModel>> GetUploadedFilesAsync(DataTablesParameters parameters, CancellationToken cancellationToken);
        Task<DataTableResult<UploadedFilesViewModel>> GetDeletedFilesAsync(DataTablesParameters parameters, CancellationToken cancellationToken);
    }

    public sealed class DmsQueryService : IDmsQueryService
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IDmsAccessService _accessService;

        public DmsQueryService(ApplicationDbContext dbContext, IDmsAccessService accessService)
        {
            _dbContext = dbContext;
            _accessService = accessService;
        }

        public async Task<List<string>> GetAccessibleCompaniesAsync(CancellationToken cancellationToken)
        {
            var companies = await _dbContext.FileDocuments
                .AsNoTracking()
                .Where(f => !string.IsNullOrEmpty(f.Company))
                .Select(f => f.Company)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync(cancellationToken);

            return companies
                .Where(company => _accessService.CanAccessCompany(company))
                .ToList();
        }

        public Task<List<string>> GetYearsAsync(string company, CancellationToken cancellationToken)
        {
            return _dbContext.FileDocuments
                .AsNoTracking()
                .Where(f => f.Company == company && !string.IsNullOrEmpty(f.Year))
                .Select(f => f.Year)
                .Distinct()
                .OrderByDescending(y => y)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<string>> GetAccessibleDepartmentsAsync(string company, string year, CancellationToken cancellationToken)
        {
            var departments = await _dbContext.FileDocuments
                .AsNoTracking()
                .Where(f => f.Company == company &&
                            f.Year == year &&
                            !string.IsNullOrEmpty(f.Department))
                .Select(f => f.Department)
                .Distinct()
                .OrderBy(d => d)
                .ToListAsync(cancellationToken);

            return departments
                .Where(department => _accessService.CanAccessDepartment(department))
                .ToList();
        }

        public Task<List<CategoryDto>> GetCategoriesAsync(string company, string year, string department, CancellationToken cancellationToken)
        {
            return _dbContext.FileDocuments
                .AsNoTracking()
                .Where(f => f.Company == company &&
                            f.Year == year &&
                            f.Department == department &&
                            !string.IsNullOrEmpty(f.Category))
                .Select(f => new CategoryDto
                {
                    Category = f.Category,
                    SubCategory = f.SubCategory
                })
                .Distinct()
                .OrderBy(c => c.Category)
                .ToListAsync(cancellationToken);
        }

        public Task<List<string>> GetSubCategoriesAsync(string company, string year, string department, string category, CancellationToken cancellationToken)
        {
            return _dbContext.FileDocuments
                .AsNoTracking()
                .Where(f => f.Company == company &&
                            f.Year == year &&
                            f.Department == department &&
                            f.Category == category &&
                            !string.IsNullOrEmpty(f.SubCategory) &&
                            f.SubCategory != "N/A")
                .Select(f => f.SubCategory)
                .Distinct()
                .OrderBy(s => s)
                .ToListAsync(cancellationToken);
        }

        public async Task<Dictionary<string, int>> GetFolderFileCountsAsync(string? company, string? year, string? department, string? category, CancellationToken cancellationToken)
        {
            var files = _dbContext.FileDocuments
                .AsNoTracking()
                .Where(f => !f.IsDeleted);

            Expression<Func<FileDocument, string>> folderKey;
            if (company == null)
            {
                folderKey = f => f.Company;
            }
            else if (year == null)
            {
                files = files.Where(f => f.Company == company);
                folderKey = f => f.Year;
            }
            else if (department == null)
            {
                files = files.Where(f => f.Company == company && f.Year == year);
                folderKey = f => f.Department;
            }
            else if (category == null)
            {
                files = files.Where(f => f.Company == company && f.Year == year && f.Department == department);
                folderKey = f => f.Category;
            }
            else
            {
                files = files.Where(f => f.Company == company && f.Year == year && f.Department == department && f.Category == category);
                folderKey = f => f.SubCategory;
            }

            var counts = await files
                .GroupBy(folderKey)
                .Select(g => new { Folder = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            return counts
                .Where(x => x.Folder != null)
                .ToDictionary(x => x.Folder, x => x.Count);
        }

        public Task<List<FileDocument>> GetFilesAsync(string company, string year, string department, string category, string? subCategory, string? fileName, CancellationToken cancellationToken)
        {
            var query = _dbContext.FileDocuments
                .AsNoTracking()
                .Where(file => file.Company == company
                               && file.Year == year
                               && file.Department == department
                               && file.Category == category
                               && !file.IsDeleted);

            query = !string.IsNullOrEmpty(subCategory)
                ? query.Where(file => file.SubCategory == subCategory)
                : query.Where(file => file.SubCategory == "N/A" || string.IsNullOrEmpty(file.SubCategory));

            if (!string.IsNullOrEmpty(fileName))
            {
                query = query.Where(file => file.Name == fileName);
            }

            return query
                .Select(file => new FileDocument
                {
                    Id = file.Id,
                    Name = file.Name,
                    Location = file.Location,
                    DateUploaded = file.DateUploaded,
                    Description = file.Description,
                    Department = file.Department,
                    Username = file.Username,
                    Category = file.Category,
                    Company = file.Company,
                    Year = file.Year,
                    SubCategory = file.SubCategory,
                    OriginalFilename = file.OriginalFilename,
                    FileSize = file.FileSize,
                    NumberOfPages = file.NumberOfPages
                })
                .OrderByDescending(file => file.DateUploaded)
                .ToListAsync(cancellationToken);
        }

        public async Task<HomeDashboardViewModel> GetDashboardStatisticsAsync(CancellationToken cancellationToken)
        {
            var username = _accessService.Username ?? string.Empty;
            var isAdmin = _accessService.IsAdmin();
            var query = _dbContext.FileDocuments
                .AsNoTracking()
                .Where(file => !file.IsDeleted);

            if (!isAdmin)
            {
                var accessibleCompanies = _accessService.GetAccessibleCompanies();
                var accessibleDepartments = _accessService.GetAccessibleDepartments();

                if (accessibleCompanies.Count == 0 || accessibleDepartments.Count == 0)
                {
                    return new HomeDashboardViewModel { Username = username };
                }

                query = query.Where(file =>
                    accessibleCompanies.Contains(file.Company) &&
                    accessibleDepartments.Contains(file.Department));
            }

            var currentDate = DateTimeHelper.GetCurrentPhilippineTime();
            var monthStart = new DateTime(currentDate.Year, currentDate.Month, 1);
            var nextMonthStart = monthStart.AddMonths(1);
            var firstChartMonth = monthStart.AddMonths(-11);

            var totals = await query
                .GroupBy(_ => 1)
                .Select(files => new
                {
                    ActiveDocuments = files.LongCount(),
                    UploadedThisMonth = files.LongCount(file =>
                        file.DateUploaded >= monthStart && file.DateUploaded < nextMonthStart),
                    TotalPages = files.Sum(file => (long)file.NumberOfPages),
                    StorageUsedBytes = files.Sum(file => file.FileSize)
                })
                .SingleOrDefaultAsync(cancellationToken);

            var mine = await _dbContext.FileDocuments
                .AsNoTracking()
                .Where(file => !file.IsDeleted && file.Username == username)
                .GroupBy(_ => 1)
                .Select(files => new
                {
                    Total = files.LongCount(),
                    ThisMonth = files.LongCount(file =>
                        file.DateUploaded >= monthStart && file.DateUploaded < nextMonthStart),
                    OcrFailed = files.LongCount(file => file.OcrStatus == OcrStatuses.Failed),
                    OcrInProgress = files.LongCount(file =>
                        file.OcrStatus == OcrStatuses.Pending || file.OcrStatus == OcrStatuses.Processing),
                    MissingBoxNumber = files.LongCount(file => string.IsNullOrWhiteSpace(file.BoxNumber))
                })
                .SingleOrDefaultAsync(cancellationToken);

            var recentDocuments = await query
                .OrderByDescending(file => file.DateUploaded)
                .Take(5)
                .Select(file => new HomeDashboardViewModel.RecentDocument(
                    file.Id,
                    file.Name,
                    file.OriginalFilename,
                    file.Category,
                    file.DateUploaded))
                .ToListAsync(cancellationToken);

            var monthlyCounts = await query
                .Where(file => file.DateUploaded >= firstChartMonth && file.DateUploaded < nextMonthStart)
                .GroupBy(file => new { file.DateUploaded.Year, file.DateUploaded.Month })
                .Select(group => new { group.Key.Year, group.Key.Month, Count = group.LongCount() })
                .ToListAsync(cancellationToken);

            var monthlyUploads = Enumerable.Range(0, 12)
                .Select(firstChartMonth.AddMonths)
                .Select(month => new HomeDashboardViewModel.CountItem(
                    month.ToString("MMM yy"),
                    monthlyCounts.FirstOrDefault(item => item.Year == month.Year && item.Month == month.Month)?.Count ?? 0))
                .ToList();

            var topCategories = await query
                .GroupBy(file => file.Category)
                .OrderByDescending(group => group.LongCount())
                .ThenBy(group => group.Key)
                .Take(5)
                .Select(group => new HomeDashboardViewModel.CountItem(group.Key, group.LongCount()))
                .ToListAsync(cancellationToken);

            return new HomeDashboardViewModel
            {
                Username = username,
                ActiveDocuments = totals?.ActiveDocuments ?? 0,
                UploadedThisMonth = totals?.UploadedThisMonth ?? 0,
                TotalPages = totals?.TotalPages ?? 0,
                StorageUsedBytes = totals?.StorageUsedBytes ?? 0,
                MyUploadsTotal = mine?.Total ?? 0,
                MyUploadsThisMonth = mine?.ThisMonth ?? 0,
                MyOcrFailed = mine?.OcrFailed ?? 0,
                MyOcrInProgress = mine?.OcrInProgress ?? 0,
                MyMissingBoxNumber = mine?.MissingBoxNumber ?? 0,
                RecentDocuments = recentDocuments,
                MonthlyUploads = monthlyUploads,
                TopCategories = topCategories,
                Admin = isAdmin
                    ? await GetAdminStatisticsAsync(query, currentDate, monthStart, nextMonthStart, cancellationToken)
                    : null
            };
        }

        private async Task<HomeDashboardViewModel.AdminStatistics> GetAdminStatisticsAsync(
            IQueryable<FileDocument> activeFiles,
            DateTime currentDate,
            DateTime monthStart,
            DateTime nextMonthStart,
            CancellationToken cancellationToken)
        {
            var last30Days = currentDate.AddDays(-30);

            var ocr = await activeFiles
                .GroupBy(_ => 1)
                .Select(files => new
                {
                    Pending = files.LongCount(file => file.OcrStatus == OcrStatuses.Pending),
                    Processing = files.LongCount(file => file.OcrStatus == OcrStatuses.Processing),
                    Failed = files.LongCount(file => file.OcrStatus == OcrStatuses.Failed),
                    OldestQueuedAt = files
                        .Where(file => file.OcrStatus == OcrStatuses.Pending)
                        .Min(file => file.OcrQueuedAt)
                })
                .SingleOrDefaultAsync(cancellationToken);

            var averageOcrSeconds = await activeFiles
                .Where(file => file.OcrStatus == OcrStatuses.Completed &&
                               file.OcrStartedAt != null &&
                               file.OcrCompletedAt >= last30Days)
                .Select(file => (double?)(file.OcrCompletedAt!.Value - file.OcrStartedAt!.Value).TotalSeconds)
                .AverageAsync(cancellationToken);

            var trash = await _dbContext.FileDocuments
                .AsNoTracking()
                .Where(file => file.IsDeleted)
                .GroupBy(_ => 1)
                .Select(files => new { Count = files.LongCount(), Bytes = files.Sum(file => file.FileSize) })
                .SingleOrDefaultAsync(cancellationToken);

            var activeAccounts = await _dbContext.Accounts.LongCountAsync(account => account.IsActive, cancellationToken);

            // shortcut: downloads are only recorded as log text, so this breaks if the "Downloaded file" wording changes; add a typed log field if it does.
            var downloadsLast30Days = await _dbContext.Logs.LongCountAsync(
                log => log.Date >= last30Days && log.Activity.StartsWith("Downloaded file"),
                cancellationToken);

            var byCompany = await activeFiles
                .GroupBy(file => file.Company)
                .OrderByDescending(group => group.Sum(file => file.FileSize))
                .Select(group => new HomeDashboardViewModel.StorageItem(group.Key, group.LongCount(), group.Sum(file => file.FileSize)))
                .ToListAsync(cancellationToken);

            var byDepartment = await activeFiles
                .GroupBy(file => file.Department)
                .OrderByDescending(group => group.Sum(file => file.FileSize))
                .Take(10)
                .Select(group => new HomeDashboardViewModel.StorageItem(group.Key, group.LongCount(), group.Sum(file => file.FileSize)))
                .ToListAsync(cancellationToken);

            var topUploaders = await activeFiles
                .Where(file => file.DateUploaded >= monthStart && file.DateUploaded < nextMonthStart)
                .GroupBy(file => file.Username)
                .OrderByDescending(group => group.LongCount())
                .ThenBy(group => group.Key)
                .Take(5)
                .Select(group => new HomeDashboardViewModel.CountItem(group.Key, group.LongCount()))
                .ToListAsync(cancellationToken);

            return new HomeDashboardViewModel.AdminStatistics
            {
                OcrPending = ocr?.Pending ?? 0,
                OcrProcessing = ocr?.Processing ?? 0,
                OcrFailed = ocr?.Failed ?? 0,
                OldestOcrQueuedAt = ocr?.OldestQueuedAt,
                AverageOcrSeconds = averageOcrSeconds,
                TrashCount = trash?.Count ?? 0,
                TrashBytes = trash?.Bytes ?? 0,
                ActiveAccounts = activeAccounts,
                DownloadsLast30Days = downloadsLast30Days,
                ByCompany = byCompany,
                ByDepartment = byDepartment,
                TopUploadersThisMonth = topUploaders
            };
        }

        public Task<DataTableResult<UploadedFilesViewModel>> GetUploadedFilesAsync(DataTablesParameters parameters, CancellationToken cancellationToken)
        {
            return GetFileTableAsync(parameters, includeDeleted: false, cancellationToken);
        }

        public Task<DataTableResult<UploadedFilesViewModel>> GetDeletedFilesAsync(DataTablesParameters parameters, CancellationToken cancellationToken)
        {
            return GetFileTableAsync(parameters, includeDeleted: true, cancellationToken);
        }

        private async Task<DataTableResult<UploadedFilesViewModel>> GetFileTableAsync(DataTablesParameters parameters, bool includeDeleted, CancellationToken cancellationToken)
        {
            var username = _accessService.Username;
            var filesQuery = _dbContext.FileDocuments
                .AsNoTracking()
                .Where(file => file.IsDeleted == includeDeleted);

            if (!_accessService.IsAdmin())
            {
                filesQuery = filesQuery.Where(file => file.Username == username);
            }

            var totalRecordsBeforeSearch = await filesQuery.CountAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(parameters.Search.Value))
            {
                var searchValue = parameters.Search.Value.Trim();
                var hasParsedDate = DateTime.TryParse(searchValue, out var searchDate);
                var searchDateStart = searchDate.Date;
                var searchDateEnd = searchDateStart.AddDays(1);

                filesQuery = filesQuery.Where(file =>
                    EF.Functions.ILike(file.Name, $"%{searchValue}%") ||
                    EF.Functions.ILike(file.Description, $"%{searchValue}%") ||
                    EF.Functions.ILike(file.Username, $"%{searchValue}%") ||
                    EF.Functions.ILike(file.BoxNumber, $"%{searchValue}%") ||
                    EF.Functions.ILike(file.SubmittedBy, $"%{searchValue}%") ||
                    EF.Functions.ILike(file.Company, $"%{searchValue}%") ||
                    EF.Functions.ILike(file.Year, $"%{searchValue}%") ||
                    EF.Functions.ILike(file.Department, $"%{searchValue}%") ||
                    EF.Functions.ILike(file.Category, $"%{searchValue}%") ||
                    EF.Functions.ILike(file.SubCategory, $"%{searchValue}%") ||
                    (hasParsedDate &&
                     file.DateUploaded >= searchDateStart &&
                     file.DateUploaded < searchDateEnd));
            }

            var recordsFiltered = await filesQuery.CountAsync(cancellationToken);

            if (parameters.Order.Count > 0)
            {
                var orderColumn = parameters.Order[0];

                if (orderColumn.Column >= 0 && orderColumn.Column < parameters.Columns.Count)
                {
                    var columnName = parameters.Columns[orderColumn.Column].Data;
                    var isAscending = orderColumn.Dir.Equals("asc", StringComparison.CurrentCultureIgnoreCase);

                    filesQuery = ApplyUploadedFilesOrdering(filesQuery, columnName, isAscending);
                }
            }
            else
            {
                filesQuery = filesQuery.OrderByDescending(file => file.DateUploaded);
            }

            var pagedData = await filesQuery
                .Skip(parameters.Start)
                .Take(parameters.Length)
                .Select(file => new UploadedFilesViewModel
                {
                    Id = file.Id,
                    Name = file.Name,
                    Description = file.Description,
                    LocationFolder = file.SubCategory == "N/A"
                        ? $"companyFolderName={file.Company}&yearFolderName={file.Year}&departmentFolderName={file.Department}&documentTypeFolderName={file.Category}&subCategoryFolder={null}&fileName={file.Name}"
                        : $"companyFolderName={file.Company}&yearFolderName={file.Year}&departmentFolderName={file.Department}&documentTypeFolderName={file.Category}&subCategoryFolder={file.SubCategory}&fileName={file.Name}",
                    UploadedBy = file.Username,
                    DateUploaded = file.DateUploaded,
                    BoxNumber = file.BoxNumber,
                    SubmittedBy = file.SubmittedBy,
                    DateSubmitted = file.DateSubmitted ?? default
                })
                .ToListAsync(cancellationToken);

            return new DataTableResult<UploadedFilesViewModel>(parameters.Draw, totalRecordsBeforeSearch, recordsFiltered, pagedData);
        }

        private static IQueryable<FileDocument> ApplyUploadedFilesOrdering(IQueryable<FileDocument> query, string columnName, bool isAscending)
        {
            return columnName switch
            {
                "name" => isAscending
                    ? query.OrderBy(file => file.Name)
                    : query.OrderByDescending(file => file.Name),
                "description" => isAscending
                    ? query.OrderBy(file => file.Description)
                    : query.OrderByDescending(file => file.Description),
                "uploadedBy" => isAscending
                    ? query.OrderBy(file => file.Username)
                    : query.OrderByDescending(file => file.Username),
                "dateUploaded" => isAscending
                    ? query.OrderBy(file => file.DateUploaded)
                    : query.OrderByDescending(file => file.DateUploaded),
                "boxNumber" => isAscending
                    ? query.OrderBy(file => file.BoxNumber)
                    : query.OrderByDescending(file => file.BoxNumber),
                "submittedBy" => isAscending
                    ? query.OrderBy(file => file.SubmittedBy)
                    : query.OrderByDescending(file => file.SubmittedBy),
                "dateSubmitted" => isAscending
                    ? query.OrderBy(file => file.DateSubmitted)
                    : query.OrderByDescending(file => file.DateSubmitted),
                _ => isAscending
                    ? query.OrderBy(file => file.DateUploaded)
                    : query.OrderByDescending(file => file.DateUploaded)
            };
        }
    }

    public sealed record DataTableResult<T>(int Draw, int RecordsTotal, int RecordsFiltered, IReadOnlyCollection<T> Data);
}
