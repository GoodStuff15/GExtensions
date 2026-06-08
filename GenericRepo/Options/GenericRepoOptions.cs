namespace GenericRepo.Options
{
    public class GenericRepoOptions
    {
        public bool UseSoftDelete { get; set; } = false;
        public bool UseAuditFields { get; set; } = false;

        // Defaults for ListAsync pagination
        public int DefaultPageSize { get; set; } = 20;

        public int MaxPageSize { get; set; } = 100;

        // Whether to use split queries by default
        public bool UseSplitQuery { get; set; } = true;

        // Whether to use AsNoTracking by default on read operations
        public bool NoTrackingByDefault { get; set; } = true;
    }
}
