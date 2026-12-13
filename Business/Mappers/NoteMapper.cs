namespace TaskApi.Business.Mappers;

public static class NoteMapper
{
    public static NoteDto ToDto(Note note) => new()
    {
        Id = note.Id,
        Text = note.Text,
        Details = note.Details,
        IsCompleted = note.IsCompleted,
        CreatedAt = note.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
        IsDateEnabled = note.IsDateEnabled,
        IsTimeEnabled = note.IsTimeEnabled,
        Date = note.Date,
        Time = note.Time
    };

    public static Note ToEntity(SaveNoteDto dto, string userLogin)
    {
        var note = new Note { UserLogin = userLogin };
        ApplyToEntity(note, dto);
        return note;
    }

    public static void ApplyToEntity(Note note, SaveNoteDto dto)
    {
        note.Text = dto.Text;
        note.Details = dto.Details;
        note.IsCompleted = dto.IsCompleted;
        note.IsDateEnabled = dto.IsDateEnabled;
        note.IsTimeEnabled = dto.IsTimeEnabled;
        note.Date = dto.Date;
        note.Time = dto.Time;
    }
}
