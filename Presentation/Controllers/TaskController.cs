    using Contract.DTOs;
    using Contract.Services;
    using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Threading.Tasks;

    namespace Presentation.Controllers
    {
        [Route("api/[controller]")]
        [ApiController]
        public class TaskController : ControllerBase
        {
            private readonly IGenericService<TaskDTO, TaskItem> _genericService;
            private readonly ITaksService _taskService;
            private readonly ITaskAttachmentService _taskAttachmentService;
            private readonly INotificationService _notificationService;

            public TaskController(IGenericService<TaskDTO, TaskItem> genericService, ITaksService taskService, ITaskAttachmentService taskAttachmentService, INotificationService notificationService)
            {
                _genericService = genericService;
                _taskService = taskService;
                _taskAttachmentService = taskAttachmentService;
                _notificationService = notificationService;
            }
        [Authorize]
        [HttpPost("CreateTask")]
        public async Task<IActionResult> CreateTask([FromForm] TaskDTO taskDto, [FromForm] List<IFormFile> files)
        {
            

            var createdTask = await _genericService.AddAsync(taskDto);

            if (files != null && files.Count > 0)
            {
                var uploadTasks = files.Select(async file =>
                {
                    using var ms = new MemoryStream();
                    await file.CopyToAsync(ms);

                    var fileDto = new FileDto
                    {
                        FileName = file.FileName,
                        ContentType = file.ContentType,
                        Content = ms.ToArray()
                    };

                    await _taskAttachmentService.UploadAndSaveAsync(createdTask.Id, fileDto, taskDto.CreatedByUserId);
                });

                await Task.WhenAll(uploadTasks);
            }
            if(taskDto.AssignedToUserId != null)
            {
                await _notificationService.NotifyTaskAssignedAsync(taskDto.AssignedToUserId,createdTask.Title,createdTask.Id);

            }


            return Ok(createdTask);
        }
        [Authorize]
        [HttpGet("GetTask/{id}")]
        public async Task<IActionResult> GetTask(int id)
        {
            var task = await _genericService.GetByIdAsync(id, query => query
                .Include(t => t.Attachments)
                .Include(t => t.TaskComments)
                    .ThenInclude(c => c.User));
            if (task == null)
            {
                return NotFound();
            }
            return Ok(task);
        }
        [Authorize]
        [HttpPut("UpdateTask")]
        public async Task<IActionResult> UpdateTask([FromBody] TaskDTO taskDto)
        {
            
            if(taskDto == null || taskDto.Id == 0)
            {
                return BadRequest("Yanlış və ya boş tapşırıq məlumatı.");
            }
            var updatedTask = await _genericService.UpdateAsync(taskDto);

         
            

            return Ok("Dəyişikliklər  Qeyd Olundu");
        }
        [Authorize]
        [HttpPost("AddFilesToTask/{taskId}")]
        public async Task<IActionResult> AddFilesToTask(int taskId, [FromForm] List<IFormFile>? files, [FromForm] string userId)
        {
            if (files == null || files.Count == 0)
                return BadRequest("Fayl göndərilməyib.");

            var uploadTasks = files.Select(async file =>
            {
                using var ms = new MemoryStream();
                await file.CopyToAsync(ms);

                var fileDto = new FileDto
                {
                    FileName = file.FileName,
                    ContentType = file.ContentType,
                    Content = ms.ToArray()
                };

                await _taskAttachmentService.UploadAndSaveAsync(taskId, fileDto, userId);
            });

            await Task.WhenAll(uploadTasks);

            return Ok("Fayllar uğurla əlavə olundu.");
        }

        [Authorize]
        [HttpGet("GetAllTask")]
        public async Task<IActionResult> GetAllTask()
        {
            var tasks = await _genericService.GetAllAsync();
            return Ok(tasks);
        }
        [Authorize]
        [HttpDelete("DeleteTask/{id}")]
        public async Task<IActionResult> DeleteTask(int id)
        {
            var result = await _genericService.DeleteAsync(id);
            if (!result)
            {
                return NotFound();
            }
            return NoContent();
        }
        [Authorize]
        [HttpPost("AddComment")]
        public async Task<IActionResult> AddComment(int taskId, string userId, string comment)
        {
            await _taskService.AddComment(taskId, userId, comment);
            return Ok();
        }
        [Authorize]
        [HttpPost("AssignTask")]
        public async Task<IActionResult> AssignTask(int taskId, string userId)
        {
            await _taskService.AssignTaskAsync(taskId, userId);
            return Ok();
        }
        [Authorize]
        [HttpPost("UnAssignTask")]
        public async Task<IActionResult> UnAssignTask(int taskId, string userId)
        {
            await _taskService.UnAssingTaskAsync(taskId, userId);
            return Ok();
        }

    }
}
