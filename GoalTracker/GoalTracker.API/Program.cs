using Microsoft.EntityFrameworkCore;

using GoalTracker.Infrastructure.Data;
using GoalTracker.Core.Interfaces;
using GoalTracker.Infrastructure.Repositories;

namespace GoalTracker.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddScoped<IGoalRepository, GoalRepository>();
            builder.Services.AddScoped<ITaskItemRepository, TaskItemRepository>();

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.MapControllers();

            app.Run();
        }
    }
}
