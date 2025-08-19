using GameLobby.Api.Models;
using GameLobby.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameLobby.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LobbyController : ControllerBase
    {
        private readonly ILobbyService _lobbyService;

        public LobbyController(ILobbyService lobbyService)
        {
            _lobbyService = lobbyService;
        }

        [HttpPost("join")]
        public async Task<IActionResult> Join([FromBody] JoinRequest request, CancellationToken cancellationToken)
        {
            var playerId = string.IsNullOrWhiteSpace(request.PlayerId) ? Guid.NewGuid().ToString("N") : request.PlayerId!;

            var result = await _lobbyService.JoinLobbyAsync(playerId, cancellationToken);

            return result.Status switch
            {
                JoinLobbyStatus.Joined => Ok(new JoinResponse
                {
                    LobbyId = result.LobbyId!,
                    Message = $"You have joined the lobby with ID {result.LobbyId}"
                }),
                JoinLobbyStatus.LobbyClosed => Conflict(new ErrorResponse
                {
                    Error = "LobbyClosed",
                    Message = "The lobby is closed. No further joins are accepted."
                }),
                _ => StatusCode(500, new ErrorResponse { Error = "Unknown", Message = "An unknown error occurred." })
            };
        }

        [HttpGet("{lobbyId}/status")]
        public async Task<IActionResult> GetStatus([FromRoute] string lobbyId, CancellationToken cancellationToken)
        {
            var status = await _lobbyService.GetLobbyStatusAsync(lobbyId, cancellationToken);
            if (status is null)
            {
                return NotFound(new ErrorResponse { Error = "NotFound", Message = "Lobby not found." });
            }

            return Ok(status);
        }
    }
}


