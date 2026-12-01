using System;
using CustomerDesk.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

#nullable disable

namespace CustomerDesk.Api.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261201100000_RemoveUsers")]
partial class RemoveUsers
{
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
#pragma warning disable 612, 618
        modelBuilder.HasAnnotation("ProductVersion", "10.0.15");

        modelBuilder.Entity("CustomerDesk.Api.Models.Customer", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<DateTime>("CreatedAt").HasColumnType("TEXT");
            b.Property<string>("Email").IsRequired().HasColumnType("TEXT");
            b.Property<string>("FullName").IsRequired().HasColumnType("TEXT");
            b.Property<bool>("IsDeleted").HasColumnType("INTEGER");
            b.Property<string>("Phone").IsRequired().HasColumnType("TEXT");
            b.Property<DateTime?>("UpdatedAt").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("Email").IsUnique().HasFilter("\"IsDeleted\" = 0");
            b.HasIndex("Phone").IsUnique().HasFilter("\"IsDeleted\" = 0");
            b.ToTable("Customers");
        });
#pragma warning restore 612, 618
    }
}
