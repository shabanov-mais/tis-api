namespace TaskApi.Business.Dtos.Requests;

public class AssignSubTaskDto
{
    public List<Guid> AssigneeIds { get; set; } = [];
}

public class ReviewSubTaskDto
{
    public bool Approve { get; set; }
}
