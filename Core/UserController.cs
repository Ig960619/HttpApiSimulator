using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using HttpApiSimulator.Models;
using HttpApiSimulator.Repositories;

namespace HttpApiSimulator.Core
{
    public class UserController
    {
        private readonly UserRepository _repository;

        public UserController(UserRepository repository)
        {
            _repository = repository;
        }

        public async Task HandleAsync(HttpListenerContext context, string method, int? id)
        {
            try
            {
                switch (method.ToUpper())
                {
                    case "GET":
                        if (id.HasValue)
                            await GetByIdAsync(context, id.Value);
                        else
                            await GetAllAsync(context);
                        break;

                    case "POST":
                        await CreateAsync(context);
                        break;

                    case "PUT":
                        if (id.HasValue)
                            await UpdateAsync(context, id.Value);
                        else
                            await SendErrorResponse(context, 400, "User ID is required for PUT request");
                        break;

                    case "DELETE":
                        if (id.HasValue)
                            await DeleteAsync(context, id.Value);
                        else
                            await SendErrorResponse(context, 400, "User ID is required for DELETE request");
                        break;

                    default:
                        await SendErrorResponse(context, 405, "Method not allowed");
                        break;
                }
            }
            catch (Exception ex)
            {
                await SendErrorResponse(context, 500, $"Internal server error: {ex.Message}");
            }
        }

        private async Task GetAllAsync(HttpListenerContext context)
        {
            var users = _repository.GetAll();
            var response = new ApiResponse<List<User>>
            {
                Success = true,
                Data = users,
                Message = "Users retrieved successfully"
            };

            await SendJsonResponse(context, 200, response);
        }

        private async Task GetByIdAsync(HttpListenerContext context, int id)
        {
            var user = _repository.GetById(id);

            if (user == null)
            {
                var errorResponse = new ApiResponse<User>
                {
                    Success = false,
                    Data = null,
                    Message = $"User with ID {id} not found"
                };
                await SendJsonResponse(context, 404, errorResponse);
            }
            else
            {
                var response = new ApiResponse<User>
                {
                    Success = true,
                    Data = user,
                    Message = "User retrieved successfully"
                };
                await SendJsonResponse(context, 200, response);
            }
        }

        private async Task CreateAsync(HttpListenerContext context)
        {
            try
            {
                var user = await ReadRequestBodyAsync<User>(context);

                if (user == null || string.IsNullOrWhiteSpace(user.Name) || string.IsNullOrWhiteSpace(user.Email))
                {
                    await SendErrorResponse(context, 400, "Invalid user data. Name and Email are required");
                    return;
                }

                var createdUser = _repository.Create(user);
                var response = new ApiResponse<User>
                {
                    Success = true,
                    Data = createdUser,
                    Message = "User created successfully"
                };

                await SendJsonResponse(context, 201, response);
            }
            catch (JsonException)
            {
                await SendErrorResponse(context, 400, "Invalid JSON format");
            }
        }

        private async Task UpdateAsync(HttpListenerContext context, int id)
        {
            try
            {
                var user = await ReadRequestBodyAsync<User>(context);

                if (user == null || string.IsNullOrWhiteSpace(user.Name) || string.IsNullOrWhiteSpace(user.Email))
                {
                    await SendErrorResponse(context, 400, "Invalid user data. Name and Email are required");
                    return;
                }

                var updatedUser = _repository.Update(id, user);

                if (updatedUser == null)
                {
                    var errorResponse = new ApiResponse<User>
                    {
                        Success = false,
                        Data = null,
                        Message = $"User with ID {id} not found"
                    };
                    await SendJsonResponse(context, 404, errorResponse);
                }
                else
                {
                    var response = new ApiResponse<User>
                    {
                        Success = true,
                        Data = updatedUser,
                        Message = "User updated successfully"
                    };
                    await SendJsonResponse(context, 200, response);
                }
            }
            catch (JsonException)
            {
                await SendErrorResponse(context, 400, "Invalid JSON format");
            }
        }

        private async Task DeleteAsync(HttpListenerContext context, int id)
        {
            var deleted = _repository.Delete(id);

            if (!deleted)
            {
                var errorResponse = new ApiResponse<bool>
                {
                    Success = false,
                    Data = false,
                    Message = $"User with ID {id} not found"
                };
                await SendJsonResponse(context, 404, errorResponse);
            }
            else
            {
                var response = new ApiResponse<bool>
                {
                    Success = true,
                    Data = true,
                    Message = "User deleted successfully"
                };
                await SendJsonResponse(context, 200, response);
            }
        }

        private async Task<T> ReadRequestBodyAsync<T>(HttpListenerContext context)
        {
            using (var reader = new StreamReader(context.Request.InputStream, context.Request.ContentEncoding))
            {
                var body = await reader.ReadToEndAsync();
                return JsonSerializer.Deserialize<T>(body, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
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

        private async Task SendErrorResponse(HttpListenerContext context, int statusCode, string message)
        {
            var response = new ApiResponse<object>
            {
                Success = false,
                Data = null,
                Message = message
            };

            await SendJsonResponse(context, statusCode, response);
        }
    }
}
