using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using HttpApiSimulator.Models;
using HttpApiSimulator.Services;

namespace HttpApiSimulator.Core
{
    public class RequestRouter
    {
        private readonly AuthMiddleware _authMiddleware;
        private readonly UserController _userController;
        private readonly LogService _logService;

        public RequestRouter(AuthMiddleware authMiddleware, UserController userController, LogService logService)
        {
            _authMiddleware = authMiddleware;
            _userController = userController;
            _logService = logService;
        }

        public async Task RouteAsync(HttpListenerContext context)
        {
            var request = context.Request;
            var path = request.Url?.AbsolutePath ?? "/";
            var method = request.HttpMethod;

            // Log incoming request
            _logService.LogRequest(method, path);

            try
            {
                // Apply authentication middleware
                if (!_authMiddleware.Authorize(request, out string errorMessage))
                {
                    await SendUnauthorizedResponse(context, errorMessage);
                    return;
                }

                // Route to appropriate controller
                if (path.StartsWith("/api/users", StringComparison.OrdinalIgnoreCase))
                {
                    await RouteToUserController(context, path, method);
                }
                else
                {
                    await SendNotFoundResponse(context, $"Unknown route: {path}");
                }
            }
            catch (Exception ex)
            {
                await SendErrorResponse(context, 500, $"Internal server error: {ex.Message}");
            }
        }

        private async Task RouteToUserController(HttpListenerContext context, string path, string method)
        {
            // Parse path to extract ID if present
            // Expected formats: /api/users or /api/users/{id}
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

            int? userId = null;

            // segments[0] = "api", segments[1] = "users", segments[2] = "{id}" (optional)
            if (segments.Length > 2)
            {
                if (int.TryParse(segments[2], out int id))
                {
                    userId = id;
                }
                else
                {
                    await SendErrorResponse(context, 400, "Invalid user ID format");
                    return;
                }
            }

            // Validate method support
            var supportedMethods = new[] { "GET", "POST", "PUT", "DELETE" };
            if (!supportedMethods.Contains(method.ToUpper()))
            {
                await SendMethodNotAllowedResponse(context, method);
                return;
            }

            // Delegate to UserController
            await _userController.HandleAsync(context, method, userId);
        }

        private async Task SendUnauthorizedResponse(HttpListenerContext context, string message)
        {
            var response = new ApiResponse<object>
            {
                Success = false,
                Data = null,
                Message = message
            };

            await SendJsonResponse(context, 401, response);
            _logService.LogResponse(401, message);
        }

        private async Task SendNotFoundResponse(HttpListenerContext context, string message)
        {
            var response = new ApiResponse<object>
            {
                Success = false,
                Data = null,
                Message = message
            };

            await SendJsonResponse(context, 404, response);
            _logService.LogResponse(404, message);
        }

        private async Task SendMethodNotAllowedResponse(HttpListenerContext context, string method)
        {
            var message = $"Method {method} is not allowed";
            var response = new ApiResponse<object>
            {
                Success = false,
                Data = null,
                Message = message
            };

            await SendJsonResponse(context, 405, response);
            _logService.LogResponse(405, message);
        }

        private async Task SendErrorResponse(HttpListenerContext context, int statusCode, string message)
        {
            var response = new ApiResponse<object>
            {
                Success = false,
                Data = null,
                Message = message
            };

            await SendJsonResponse(context, statusCode, response);
            _logService.LogResponse(statusCode, message);
        }

        private async Task SendJsonResponse<T>(HttpListenerContext context, int statusCode, ApiResponse<T> response)
        {
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json";

            var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            });

            var buffer = Encoding.UTF8.GetBytes(json);
            context.Response.ContentLength64 = buffer.Length;
            await context.Response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
            context.Response.Close();
        }
    }
}
