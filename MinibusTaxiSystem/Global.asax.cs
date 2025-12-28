using Microsoft.AspNet.Identity.EntityFramework;
using Microsoft.AspNet.Identity;
using MinibusTaxiSystem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;

namespace MinibusTaxiSystem
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
            // Create all roles but only hard-code Admin user
            SeedRolesAndAdmin();
        }
        private void SeedRolesAndAdmin()
        {
            try
            {
                using (var context = new ApplicationDbContext())
                {
                    var roleManager = new RoleManager<IdentityRole>(new RoleStore<IdentityRole>(context));
                    var userManager = new UserManager<ApplicationUser>(new UserStore<ApplicationUser>(context));

                    // Create all application roles
                    string[] applicationRoles = { "Admin", "Driver", "Owner", "Customer" };

                    foreach (var roleName in applicationRoles)
                    {
                        if (!roleManager.RoleExists(roleName))
                        {
                            var role = new IdentityRole(roleName);
                            roleManager.Create(role);
                        }
                    }

                    // ONLY hard-code the Admin user - other users must register
                    var adminEmail = "admin@taxi.com";
                    var adminUser = userManager.FindByEmail(adminEmail);

                    if (adminUser == null)
                    {
                        adminUser = new ApplicationUser
                        {
                            UserName = adminEmail,
                            Email = adminEmail,
                            FirstName = "System",
                            LastName = "Administrator",
                            Phone = "0123456789",
                            EmailConfirmed = true
                        };

                        var result = userManager.Create(adminUser, "Admin@123");
                        if (result.Succeeded)
                        {
                            userManager.AddToRole(adminUser.Id, "Admin");
                        }
                    }
                    else
                    {
                        // Ensure existing admin user has Admin role
                        if (!userManager.IsInRole(adminUser.Id, "Admin"))
                        {
                            userManager.AddToRole(adminUser.Id, "Admin");
                        }
                    }

                    context.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Seeding failed: {ex.Message}");
            }
        }
    }
}
