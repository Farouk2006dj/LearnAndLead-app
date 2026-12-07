using LearnAndLeadBackend.BLL.DTOs.Category;
using LearnAndLeadBackend.BLL.Extensions;
using LearnAndLeadBackend.BLL.Services;
using LearnAndLeadBackend.BLL.DTOs.Course;
using LearnAndLeadBackend.BLL.DTOs.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LearnAndLeadBackend.Controllers
{
    [Route("api/Categories")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;
        public CategoriesController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        [AllowAnonymous]
        [HttpGet(Name = "GetAllCategories")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllCategories()
        {
            var result = await _categoryService.GetAllCategories();

            return result.ToActionResult(this);
        }

        [AllowAnonymous]
        [HttpGet("{ID}", Name = "GetCategoryById")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetCategoryById(int ID)
        {
            if (ID < 0)
                return BadRequest("Invalid ID");

            var result = await _categoryService.GetCategoryByID(ID);

            return result.ToActionResult(this);
        }


        [AllowAnonymous]
        [HttpGet("By-Title/{Title}", Name = "GetCategoryByTitle")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetCategoryByTitle(string Title)
        {

            var result = await _categoryService.GetCategoryByTitle(Title);

            return result.ToActionResult(this);
        }





        //only admin can add new categories
        [Authorize(Roles = "Admin")]
        [HttpPost(Name = "AddNewCategory")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> AddNewCategory(AddCategoryDto categoryDto)
        {
            var result = await _categoryService.AddNewCategory(categoryDto);
            if (result.Success)
            {
                return CreatedAtRoute("GetCategoryById", new { ID = result?.Data?.CategoryId }, result?.Data);
            }
            return result.ToActionResult(this);
         
        }

        //only admin can update categories
        [Authorize(Roles ="Admin")]
        [HttpPut("{Id}", Name = "UpdateCategory")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateCategory(int Id, UpdateCategoryDto courseDto)
        {
            if (Id <= 0)
                BadRequest("Invalid Id");

            var result = await _categoryService.UpdateCategory(Id, courseDto);
            return result.ToActionResult(this);
        }
    }
}
