namespace TaskApi.Business.Services.Interfaces;

public interface INoteService
{
    Task<List<NoteDto>> GetAllAsync(string userLogin);
    Task<NoteDto> CreateAsync(SaveNoteDto dto, string userLogin);
    Task<NoteDto> UpdateAsync(Guid id, SaveNoteDto dto, string userLogin);
    Task DeleteAsync(Guid id, string userLogin);
}
