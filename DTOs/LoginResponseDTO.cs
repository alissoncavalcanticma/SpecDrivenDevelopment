namespace ApiUsuarios.DTOs;

public record LoginResponseDTO(string Token, string TipoToken, DateTime ExpiraEm);
