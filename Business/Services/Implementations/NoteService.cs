using TaskApi.Business.Mappers;
using TaskApi.DataAccess.Repositories.Interfaces;
using TaskApi.Business.Exceptions;
using TaskApi.Business.Services.Interfaces;

namespace TaskApi.Business.Services.Implementations;

public class NoteService : INoteService
{
    private readonly INoteRepository _noteRepository;

    public NoteService(INoteRepository noteRepository) => _noteRepository = noteRepository;

    public async Task<List<NoteDto>> GetAllAsync(string userLogin)
    {
        var notes = await _noteRepository.GetByUserLoginAsync(userLogin);
        return notes.Select(NoteMapper.ToDto).ToList();
    }

    public async Task<NoteDto> CreateAsync(SaveNoteDto dto, string userLogin)
    {
        var note = NoteMapper.ToEntity(dto, userLogin);
        await _noteRepository.AddAsync(note);
        return NoteMapper.ToDto(note);
    }

    public async Task<NoteDto> UpdateAsync(
        Guid id,
        SaveNoteDto dto,
        string userLogin)
    {
        var note = await _noteRepository.GetByIdAsync(id);
        if (note is null)
            throw new ServiceException(ServiceErrorKind.NotFound);
        if (note.UserLogin != userLogin)
            throw new ServiceException(ServiceErrorKind.Forbidden);

        NoteMapper.ApplyToEntity(note, dto);

        await _noteRepository.SaveChangesAsync();
        return NoteMapper.ToDto(note);
    }

    public async Task DeleteAsync(Guid id, string userLogin)
    {
        var note = await _noteRepository.GetByIdAsync(id);
        if (note is null)
            throw new ServiceException(ServiceErrorKind.NotFound);
        if (note.UserLogin != userLogin)
            throw new ServiceException(ServiceErrorKind.Forbidden);

        await _noteRepository.DeleteAsync(note);
    }
}
