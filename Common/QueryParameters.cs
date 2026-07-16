namespace ServiceTemplate.Common;

public class QueryParameters
{
    private const int MaxPageSize = 100;
    private int _pageSize = 10;
    private int _pageNo = 1;
    private string _sortOrder = "asc";

    public int PageNo
    {
        get => _pageNo;
        set => _pageNo = Math.Max(1, value);
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = Math.Clamp(value, 1, MaxPageSize);
    }

    public string SortBy { get; set; } = "CreatedAt";

    public string SortOrder
    {
        get => _sortOrder;
        set
        {
            if (value == "asc" || value == "desc")
                _sortOrder = value;
        }
    }
}
