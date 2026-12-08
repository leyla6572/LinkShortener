using System;
using System.Collections.Generic;
using LinkShortener.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace LinkShortener.Web.Data;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

public partial class LinkShortenerDbContext : IdentityDbContext
{
    public LinkShortenerDbContext(DbContextOptions<LinkShortenerDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<BlockedDomain> BlockedDomains { get; set; }

    public virtual DbSet<ClickLog> ClickLogs { get; set; }

    public virtual DbSet<LinkReport> LinkReports { get; set; }

    public virtual DbSet<LinkStatistic> LinkStatistics { get; set; }

    public virtual DbSet<QrcodeRecord> QrcodeRecords { get; set; }

    public virtual DbSet<Url> Urls { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {

        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<BlockedDomain>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__BlockedD__3214EC07012F7AB6");

            entity.HasIndex(e => e.DomainName, "UQ__BlockedD__64C17FF03D920B8D").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.DomainName).HasMaxLength(255);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Reason).HasMaxLength(500);
        });

        modelBuilder.Entity<ClickLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__ClickLog__3214EC0703A8CF30");

            entity.HasIndex(e => e.UrlId, "IX_ClickLogs_UrlId");

            entity.Property(e => e.ClickedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.UserAgent).HasMaxLength(255);

            entity.HasOne(d => d.Url).WithMany(p => p.ClickLogs)
                .HasForeignKey(d => d.UrlId)
                .HasConstraintName("FK_ClickLogs_Urls");
        });

        modelBuilder.Entity<LinkReport>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LinkRepo__3214EC074E97EA8B");

            entity.Property(e => e.ReportReason).HasMaxLength(500);
            entity.Property(e => e.ReportStatus)
                .HasMaxLength(30)
                .HasDefaultValue("Pending");
            entity.Property(e => e.ReportedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Url).WithMany(p => p.LinkReports)
                .HasForeignKey(d => d.UrlId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LinkReports_Urls");
        });

        modelBuilder.Entity<LinkStatistic>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__LinkStat__3214EC07FA38B42C");

            entity.HasIndex(e => new { e.UrlId, e.StatisticsDate }, "UQ_LinkStatistics_Url_Date").IsUnique();

            entity.HasOne(d => d.Url).WithMany(p => p.LinkStatistics)
                .HasForeignKey(d => d.UrlId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LinkStatistics_Urls");
        });

        modelBuilder.Entity<QrcodeRecord>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__QRCodeRe__3214EC0716EC78AE");

            entity.ToTable("QRCodeRecords");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Url).WithMany(p => p.QrcodeRecords)
                .HasForeignKey(d => d.UrlId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_QRCodeRecords_Urls");
        });

        modelBuilder.Entity<Url>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Urls__3214EC075AF2BE0A");

            entity.HasIndex(e => e.ShortCode, "IX_Urls_ShortCode");

            entity.HasIndex(e => e.ShortCode, "UQ__Urls__76E6BB82DA0D47E8").IsUnique();

            entity.Property(e => e.ClickCount).HasDefaultValue(0);
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ShortCode)
                .HasMaxLength(20)
                .IsUnicode(false);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
