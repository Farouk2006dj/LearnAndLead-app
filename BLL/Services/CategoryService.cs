using LearnAndLeadBackend.Data.Models;
using Microsoft.EntityFrameworkCore;
using LearnAndLeadBackend.BLL.DTOs.Course;
using System.Security.Policy;
using LearnAndLeadBackend.Data;
using LearnAndLeadBackend.BLL.DTOs.Category;
using LearnAndLeadBackend.BLL.Helpers;

namespace LearnAndLeadBackend.BLL.Services
{
    public interface ICategoryService
    {
        public Task<Result<CategoryResponseDto>> AddNewCategory(AddCategoryDto categoryDto);
        public Task<Result<List<CategoryResponseDto>>> GetAllCategories();
        public Task<Result<CategoryResponseDto>> GetCategoryByID(int categoryId);
        public Task<Result<CategoryResponseDto>> GetCategoryByTitle(string Title);
        public Task<Result<CategoryResponseDto>> UpdateCategory(int Id, UpdateCategoryDto categoryDto);
    }

    public class CategoryService:ICategoryService
    {
        private ElearningDbContext _dbContext;
        public CategoryService(ElearningDbContext db)
        {
            _dbContext = db;
        }

        public async Task<Result<CategoryResponseDto>> AddNewCategory(AddCategoryDto categoryDto)
        {
            if (await _dbContext.Categories.AnyAsync(c => c.Title == categoryDto.Title))
            {
                return Result<CategoryResponseDto>.Fail(new Error(ErrorType.Conflict,
                    "there is already a registered category with the given title"));
            }

            var category = new Category
            {
                Title = categoryDto.Title,
                Description = categoryDto.Description
            };

            await _dbContext.Categories.AddAsync(category);
            await _dbContext.SaveChangesAsync();

            return Result<CategoryResponseDto>.Ok(new CategoryResponseDto
            {
                CategoryId = category.CategoryId,
                Title = category.Title,
                Description = category.Description
            });
        }
        public async Task<Result<List<CategoryResponseDto>>> GetAllCategories()
        {
            var result = await _dbContext.Categories.Select(c => new CategoryResponseDto
            {
                CategoryId = c.CategoryId,
                Title = c.Title,
                Description = c.Description,
            }).ToListAsync();

            return Result<List<CategoryResponseDto>>.Ok(result);
        }
        public async Task<Result<CategoryResponseDto>> GetCategoryByID(int categoryId)
        {
            var result = await _dbContext.Categories.Select(c => new CategoryResponseDto
            {
                CategoryId = c.CategoryId,
                Title = c.Title,
                Description = c.Description
            }).FirstOrDefaultAsync(c => c.CategoryId == categoryId);

            if (result != null)
                return Result<CategoryResponseDto>.Ok(result);
            else
                return Result<CategoryResponseDto>.Fail(new Error(ErrorType.NotFound, "Category with the given Id was not found"));
        }
        public async Task<Result<CategoryResponseDto>> GetCategoryByTitle(string Title)
        {
            var result = await _dbContext.Categories.Select(c => new CategoryResponseDto
            {
                CategoryId = c.CategoryId,
                Title = c.Title,
                Description = c.Description
            }).FirstOrDefaultAsync(c => c.Title == Title);

            if (result != null)
                return Result<CategoryResponseDto>.Ok(result);
            else
                return Result<CategoryResponseDto>.Fail(new Error(ErrorType.NotFound, "Category with the given title was not found"));
        }
        public async Task<Result<CategoryResponseDto>> UpdateCategory(int Id, UpdateCategoryDto categoryDto)
        {
            var Category = await _dbContext.Categories.FindAsync(Id);

            if (Category == null)
                return Result<CategoryResponseDto>.Fail(new Error(ErrorType.NotFound, "category with the given id was not found"));

            if (await _dbContext.Categories.AnyAsync(c => c.Title == categoryDto.Title && c.CategoryId != Id))
            {
                return Result<CategoryResponseDto>.Fail(new Error(ErrorType.Conflict,
                   "there is already a registered category with the new given title"));
            }
            else
            {
                Category.Title = categoryDto.Title;
                Category.Description = categoryDto.Description;
                await _dbContext.SaveChangesAsync();
                return Result<CategoryResponseDto>.Ok(new CategoryResponseDto
                {
                    CategoryId = Category.CategoryId,
                    Title = Category.Title,
                    Description = Category.Description
                });
            }
        }

        //Block deleting a category that still has courses(or require reassigning them)
        //Courses count per category
        //Unique category name check
        //Reassign category courses to another category
    }
}
