using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using inventoryweb.Models;

namespace inventoryweb.Data;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }
    public virtual DbSet<RecordItem> RecordItems { get; set; }

    public virtual DbSet<Account> Accounts { get; set; }

    public virtual DbSet<Avr> Avrs { get; set; }

    public virtual DbSet<Borrow> Borrows { get; set; }

    public virtual DbSet<Borrowlist> Borrowlists { get; set; }

    public virtual DbSet<Bstatus> Bstatuses { get; set; }

    public virtual DbSet<Building> Buildings { get; set; }

    public virtual DbSet<From> Froms { get; set; }

    public virtual DbSet<Hdmi> Hdmis { get; set; }

    public virtual DbSet<Keyboard> Keyboards { get; set; }

    public virtual DbSet<Lan> Lans { get; set; }

    public virtual DbSet<Loc> Locs { get; set; }

    public virtual DbSet<inventoryweb.Models.Monitor> Monitors { get; set; }

    public virtual DbSet<Mouse> Mice { get; set; }
    public virtual DbSet<Sysunit> Sysunits { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<Peripernalium> Peripernalia { get; set; }

    public virtual DbSet<Powercord> Powercords { get; set; }

    public virtual DbSet<PowercordCpu> PowercordCpus { get; set; }

    public virtual DbSet<Record> Records { get; set; }

    public virtual DbSet<Report> Reports { get; set; }

    public virtual DbSet<Room> Rooms { get; set; }

    public virtual DbSet<Status> Statuses { get; set; }

    public virtual DbSet<Studentinfo> Studentinfos { get; set; }

    public virtual DbSet<TemplateNewAsset> TemplateNewAssets { get; set; }

    public virtual DbSet<TypePeri> TypePeris { get; set; }

    public virtual DbSet<Unit> Units { get; set; }

    public virtual DbSet<Yand> Yands { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {

        modelBuilder
            .UseCollation("utf8_general_ci")
            .HasCharSet("utf8");
            

        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("accounts");

            entity.HasIndex(e => e.Userid, "accounts_ibfk_1");

            entity.Property(e => e.Id)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.Password)
                .HasMaxLength(255)
                .HasColumnName("password");
            entity.Property(e => e.Userid)
                .HasColumnType("int(11)")
                .HasColumnName("userid");

            entity.HasOne(d => d.User).WithMany(p => p.Accounts)
                .HasForeignKey(d => d.Userid)
                .HasConstraintName("accounts_ibfk_1");
        });

        modelBuilder.Entity<Avr>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("avrs");

            entity.HasIndex(e => e.From, "from");

            entity.HasIndex(e => e.Locid, "locid");

            entity.HasIndex(e => e.StatusId, "status_id");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.From)
                .HasColumnType("int(11)")
                .HasColumnName("from");
            entity.Property(e => e.Locid)
                .HasColumnType("int(11)")
                .HasColumnName("locid");
            entity.Property(e => e.Serialno)
                .HasMaxLength(255)
                .HasColumnName("serialno");
            entity.Property(e => e.StatusId)
                .HasColumnType("int(11)")
                .HasColumnName("status_id");
            entity.Property(e => e.Tag)
                .HasMaxLength(255)
                .HasColumnName("tag");

            entity.HasOne(d => d.FromNavigation).WithMany(p => p.Avrs)
                .HasForeignKey(d => d.From)
                .HasConstraintName("avrs_ibfk_4");

            entity.HasOne(d => d.Loc).WithMany(p => p.Avrs)
                .HasForeignKey(d => d.Locid)
                .HasConstraintName("avrs_ibfk_2");

            entity.HasOne(d => d.Status).WithMany(p => p.Avrs)
                .HasForeignKey(d => d.StatusId)
                .HasConstraintName("avrs_ibfk_1");
        });

        modelBuilder.Entity<Borrow>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("borrow");

            entity.HasIndex(e => e.Borrowstatus, "borrowstatus");

            entity.HasIndex(e => e.ItemId, "itemid");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.Borrowstatus)
                .HasColumnType("int(11)")
                .HasColumnName("borrowstatus");
            entity.Property(e => e.Datecreated)
                .HasDefaultValueSql("current_timestamp()")
                .HasColumnType("timestamp")
                .HasColumnName("datecreated");
            entity.Property(e => e.Duedate)
                .HasColumnType("timestamp")
                .HasColumnName("duedate");
            entity.Property(e => e.ItemId)
                .HasColumnType("int(11)")
                .HasColumnName("item_id");
            entity.Property(e => e.Quantity)
                .HasColumnType("int(11)")
                .HasColumnName("quantity");
            entity.Property(e => e.Studentid)   
                .HasColumnType("int(11)")   
                .HasColumnName("studentid");
            entity.Property(e => e.RecordId)
                .HasColumnType("int(11)")
                .HasColumnName("record_id");

            entity.HasOne(d => d.BorrowstatusNavigation).WithMany(p => p.Borrows)
                .HasForeignKey(d => d.Borrowstatus)
                .HasConstraintName("borrow_ibfk_1");

            entity.HasOne(d => d.Item).WithMany(p => p.Borrows)
                .HasForeignKey(d => d.ItemId)
                .HasConstraintName("borrow_ibfk_2");
        });

        modelBuilder.Entity<Borrowlist>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("borrowlist");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.Availability).HasColumnName("availability");
            entity.Property(e => e.Name)
                .HasMaxLength(255)
                .HasColumnName("name");
            entity.Property(e => e.Pic).HasColumnName("pic");
            entity.Property(e => e.Quantity)
                .HasColumnType("int(11)")
                .HasColumnName("quantity");
        });

        modelBuilder.Entity<Bstatus>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("bstatus");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.Sts)
                .HasMaxLength(50)
                .HasColumnName("sts");
        });

        modelBuilder.Entity<Building>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("building");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.Name)
                .HasMaxLength(255)
                .HasColumnName("name");
        });

        modelBuilder.Entity<From>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("from");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.Source)
                .HasMaxLength(255)
                .HasColumnName("source");
        });

        modelBuilder.Entity<Hdmi>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("hdmi");

            entity.HasIndex(e => e.From, "from");

            entity.HasIndex(e => e.Locid, "locid");

            entity.HasIndex(e => e.StatusId, "status_id");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.From)
                .HasColumnType("int(11)")
                .HasColumnName("from");
            entity.Property(e => e.Locid)
                .HasColumnType("int(11)")
                .HasColumnName("locid");
            entity.Property(e => e.Serialno)
                .HasMaxLength(255)
                .HasColumnName("serialno");
            entity.Property(e => e.StatusId)
                .HasColumnType("int(11)")
                .HasColumnName("status_id");
            entity.Property(e => e.Tag)
                .HasMaxLength(255)
                .HasColumnName("tag");

            entity.HasOne(d => d.FromNavigation).WithMany(p => p.Hdmis)
                .HasForeignKey(d => d.From)
                .HasConstraintName("hdmi_ibfk_3");

            entity.HasOne(d => d.Loc).WithMany(p => p.Hdmis)
                .HasForeignKey(d => d.Locid)
                .HasConstraintName("hdmi_ibfk_2");

            entity.HasOne(d => d.Status).WithMany(p => p.Hdmis)
                .HasForeignKey(d => d.StatusId)
                .HasConstraintName("hdmi_ibfk_1");
        });

        modelBuilder.Entity<Keyboard>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("keyboard");

            entity.HasIndex(e => e.From, "from");

            entity.HasIndex(e => e.Locid, "locid");

            entity.HasIndex(e => e.StatusId, "status_id");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.From)
                .HasColumnType("int(11)")
                .HasColumnName("from");
            entity.Property(e => e.Locid)
                .HasColumnType("int(11)")
                .HasColumnName("locid");
            entity.Property(e => e.Serialno)
                .HasMaxLength(255)
                .HasColumnName("serialno");
            entity.Property(e => e.StatusId)
                .HasColumnType("int(11)")
                .HasColumnName("status_id");
            entity.Property(e => e.Tag)
                .HasMaxLength(255)
                .HasColumnName("tag");

            entity.HasOne(d => d.FromNavigation).WithMany(p => p.Keyboards)
                .HasForeignKey(d => d.From)
                .HasConstraintName("keyboard_ibfk_3");

            entity.HasOne(d => d.Loc).WithMany(p => p.Keyboards)
                .HasForeignKey(d => d.Locid)
                .HasConstraintName("keyboard_ibfk_2");

            entity.HasOne(d => d.Status).WithMany(p => p.Keyboards)
                .HasForeignKey(d => d.StatusId)
                .HasConstraintName("keyboard_ibfk_1");
        });

        modelBuilder.Entity<Lan>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("lan");

            entity.HasIndex(e => e.From, "from");

            entity.HasIndex(e => e.Locid, "locid");

            entity.HasIndex(e => e.StatusId, "status_id");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.From)
                .HasColumnType("int(11)")
                .HasColumnName("from");
            entity.Property(e => e.Locid)
                .HasColumnType("int(11)")
                .HasColumnName("locid");
            entity.Property(e => e.Serialno)
                .HasMaxLength(255)
                .HasColumnName("serialno");
            entity.Property(e => e.StatusId)
                .HasColumnType("int(11)")
                .HasColumnName("status_id");
            entity.Property(e => e.Tag)
                .HasMaxLength(255)
                .HasColumnName("tag");

            entity.HasOne(d => d.FromNavigation).WithMany(p => p.Lans)
                .HasForeignKey(d => d.From)
                .HasConstraintName("lan_ibfk_3");

            entity.HasOne(d => d.Loc).WithMany(p => p.Lans)
                .HasForeignKey(d => d.Locid)
                .HasConstraintName("lan_ibfk_2");

            entity.HasOne(d => d.Status).WithMany(p => p.Lans)
                .HasForeignKey(d => d.StatusId)
                .HasConstraintName("lan_ibfk_1");
        });

        modelBuilder.Entity<Loc>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("loc");

            entity.HasIndex(e => e.Buildingid, "buildingid");

            entity.HasIndex(e => e.Roomid, "roomid");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.Buildingid)
                .HasColumnType("int(11)")
                .HasColumnName("buildingid");
            entity.Property(e => e.Roomid)
                .HasColumnType("int(11)")
                .HasColumnName("roomid");

            entity.HasOne(d => d.Building).WithMany(p => p.Locs)
                .HasForeignKey(d => d.Buildingid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("loc_ibfk_1");

            entity.HasOne(d => d.Room).WithMany(p => p.Locs)
                .HasForeignKey(d => d.Roomid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("loc_ibfk_2");
        });

        modelBuilder.Entity<inventoryweb.Models.Monitor>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("monitor");

            entity.HasIndex(e => e.From, "from");

            entity.HasIndex(e => e.Locid, "locid");

            entity.HasIndex(e => e.StatusId, "status_id");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.From)
                .HasColumnType("int(11)")
                .HasColumnName("from");
            entity.Property(e => e.Locid)
                .HasColumnType("int(11)")
                .HasColumnName("locid");
            entity.Property(e => e.Serialno)
                .HasMaxLength(255)
                .HasColumnName("serialno");
            entity.Property(e => e.StatusId)
                .HasColumnType("int(11)")
                .HasColumnName("status_id");
            entity.Property(e => e.Tag)
                .HasMaxLength(255)
                .HasColumnName("tag");

            entity.HasOne(d => d.FromNavigation).WithMany(p => p.Monitors)
                .HasForeignKey(d => d.From)
                .HasConstraintName("monitor_ibfk_3");

            entity.HasOne(d => d.Loc).WithMany(p => p.Monitors)
                .HasForeignKey(d => d.Locid)
                .HasConstraintName("monitor_ibfk_2");

            entity.HasOne(d => d.Status).WithMany(p => p.Monitors)
                .HasForeignKey(d => d.StatusId)
                .HasConstraintName("monitor_ibfk_1");
        });

        modelBuilder.Entity<Mouse>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("mouse");

            entity.HasIndex(e => e.From, "from");

            entity.HasIndex(e => e.Locid, "locid");

            entity.HasIndex(e => e.StatusId, "status_id");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.From)
                .HasColumnType("int(11)")
                .HasColumnName("from");
            entity.Property(e => e.Locid)
                .HasColumnType("int(11)")
                .HasColumnName("locid");
            entity.Property(e => e.Serialno)
                .HasMaxLength(255)
                .HasColumnName("serialno");
            entity.Property(e => e.StatusId)
                .HasColumnType("int(11)")
                .HasColumnName("status_id");
            entity.Property(e => e.Tag)
                .HasMaxLength(255)
                .HasColumnName("tag");

            entity.HasOne(d => d.FromNavigation).WithMany(p => p.Mice)
                .HasForeignKey(d => d.From)
                .HasConstraintName("mouse_ibfk_3");

            entity.HasOne(d => d.Loc).WithMany(p => p.Mice)
                .HasForeignKey(d => d.Locid)
                .HasConstraintName("mouse_ibfk_2");

            entity.HasOne(d => d.Status).WithMany(p => p.Mice)
                .HasForeignKey(d => d.StatusId)
                .HasConstraintName("mouse_ibfk_1");
        });

        modelBuilder.Entity<Sysunit>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("sysunit");

            entity.HasIndex(e => e.From, "from");

            entity.HasIndex(e => e.Locid, "locid");

            entity.HasIndex(e => e.StatusId, "status_id");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.From)
                .HasColumnType("int(11)")
                .HasColumnName("from");
            entity.Property(e => e.Locid)
                .HasColumnType("int(11)")
                .HasColumnName("locid");
            entity.Property(e => e.Serialno)
                .HasMaxLength(255)
                .HasColumnName("serialno");
            entity.Property(e => e.StatusId)
                .HasColumnType("int(11)")
                .HasColumnName("status_id");
            entity.Property(e => e.Tag)
                .HasMaxLength(255)
                .HasColumnName("tag");

            entity.HasOne(d => d.FromNavigation).WithMany(p => p.Sysunits)
                .HasForeignKey(d => d.From)
                .HasConstraintName("sysunit_ibfk_3");

            entity.HasOne(d => d.Loc).WithMany(p => p.Sysunits)
                .HasForeignKey(d => d.Locid)
                .HasConstraintName("sysunit_ibfk_2");

            entity.HasOne(d => d.Status).WithMany(p => p.Sysunits)
                .HasForeignKey(d => d.StatusId)
                .HasConstraintName("sysunit_ibfk_1");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("notifications");

            entity.HasIndex(e => e.Studentid, "notifications_relation_1");

            entity.Property(e => e.Id)
                .HasColumnType("int(10) unsigned")
                .HasColumnName("id");
            entity.Property(e => e.Date)
                .HasColumnType("datetime")
                .HasColumnName("date");
            entity.Property(e => e.Notif)
                .HasMaxLength(500)
                .HasColumnName("notif");
            entity.Property(e => e.Read).HasColumnName("read");
            entity.Property(e => e.Studentid)
                .HasColumnType("int(11)")
                .HasColumnName("studentid");

            entity.HasOne(d => d.Student).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.Studentid)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("notifications_relation_1");
        });

        modelBuilder.Entity<Peripernalium>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("peripernalia");

            entity.HasIndex(e => e.AvrId, "avr_id");

            entity.HasIndex(e => e.HdmiId, "hdmi_id");

            entity.HasIndex(e => e.LanId, "lan_id");

            entity.HasIndex(e => e.PowercordId, "powercord_id");

            entity.HasIndex(e => e.PowercordCpuId, "powercordcpu_id");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.AvrId)
                .HasColumnType("int(11)")
                .HasColumnName("avr_id");
            entity.Property(e => e.HdmiId)
                .HasColumnType("int(11)")
                .HasColumnName("hdmi_id");
            entity.Property(e => e.LanId)
                .HasColumnType("int(11)")
                .HasColumnName("lan_id");
            entity.Property(e => e.PowercordId)
                .HasColumnType("int(11)")
                .HasColumnName("powercord_id");
            entity.Property(e => e.PowercordCpuId)
                .HasColumnType("int(11)")
                .HasColumnName("powercordcpu_id");

            entity.HasOne(d => d.Avr).WithMany(p => p.Peripernalia)
                .HasForeignKey(d => d.AvrId)
                .HasConstraintName("peripernalia_ibfk_1");

            entity.HasOne(d => d.Hdmi).WithMany(p => p.Peripernalia)
                .HasForeignKey(d => d.HdmiId)
                .HasConstraintName("peripernalia_ibfk_3");

            entity.HasOne(d => d.Lan).WithMany(p => p.Peripernalia)
                .HasForeignKey(d => d.LanId)
                .HasConstraintName("peripernalia_ibfk_2");

            entity.HasOne(d => d.Powercord).WithMany(p => p.Peripernalia)
                .HasForeignKey(d => d.PowercordId)
                .HasConstraintName("peripernalia_ibfk_4");

            entity.HasOne(d => d.PowercordCpu).WithMany(p => p.Peripernalia)
                .HasForeignKey(d => d.PowercordCpuId)
                .HasConstraintName("peripernalia_ibfk_5");
        });

        modelBuilder.Entity<Powercord>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("powercord");

            entity.HasIndex(e => e.From, "from");

            entity.HasIndex(e => e.Locid, "locid");

            entity.HasIndex(e => e.StatusId, "status_id");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.From)
                .HasColumnType("int(11)")
                .HasColumnName("from");
            entity.Property(e => e.Locid)
                .HasColumnType("int(11)")
                .HasColumnName("locid");
            entity.Property(e => e.Serialno)
                .HasMaxLength(255)
                .HasColumnName("serialno");
            entity.Property(e => e.StatusId)
                .HasColumnType("int(11)")
                .HasColumnName("status_id");
            entity.Property(e => e.Tag)
                .HasMaxLength(255)
                .HasColumnName("tag");

            entity.HasOne(d => d.FromNavigation).WithMany(p => p.Powercords)
                .HasForeignKey(d => d.From)
                .HasConstraintName("powercord_ibfk_3");

            entity.HasOne(d => d.Loc).WithMany(p => p.Powercords)
                .HasForeignKey(d => d.Locid)
                .HasConstraintName("powercord_ibfk_2");

            entity.HasOne(d => d.Status).WithMany(p => p.Powercords)
                .HasForeignKey(d => d.StatusId)
                .HasConstraintName("powercord_ibfk_1");
        });

        modelBuilder.Entity<PowercordCpu>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("powercordcpu");

            entity.HasIndex(e => e.From, "from");

            entity.HasIndex(e => e.Locid, "locid");

            entity.HasIndex(e => e.StatusId, "status_id");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.From)
                .HasColumnType("int(11)")
                .HasColumnName("from");
            entity.Property(e => e.Locid)
                .HasColumnType("int(11)")
                .HasColumnName("locid");
            entity.Property(e => e.Serialno)
                .HasMaxLength(255)
                .HasColumnName("serialno");
            entity.Property(e => e.StatusId)
                .HasColumnType("int(11)")
                .HasColumnName("status_id");
            entity.Property(e => e.Tag)
                .HasMaxLength(255)
                .HasColumnName("tag");

            entity.HasOne(d => d.FromNavigation).WithMany(p => p.PowercordCpus)
                .HasForeignKey(d => d.From)
                .HasConstraintName("powercordcpu_ibfk_3");

            entity.HasOne(d => d.Loc).WithMany(p => p.PowercordCpus)
                .HasForeignKey(d => d.Locid)
                .HasConstraintName("powercordcpu_ibfk_2");

            entity.HasOne(d => d.Status).WithMany(p => p.PowercordCpus)
                .HasForeignKey(d => d.StatusId)
                .HasConstraintName("powercordcpu_ibfk_1");
        });

        modelBuilder.Entity<Record>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("record");

            entity.HasIndex(e => e.Borrowid, "borrowid");

            entity.Property(e => e.Id)
                .HasColumnType("int")
                .HasColumnName("id");
            entity.Property(e => e.Borrowid)
                .HasColumnType("int(11)")
                .HasColumnName("borrowid");
            entity.Property(e => e.Dateissued)
                .HasColumnType("timestamp")
                .HasColumnName("dateissued");
            entity.Property(e => e.Datereturned)
                .HasColumnType("timestamp")
                .HasColumnName("datereturned");
            entity.Property(e => e.Releasedby)
                .HasMaxLength(255)
                .HasColumnName("releasedby");

            entity.HasOne(d => d.Borrow).WithMany(p => p.Records)
                .HasForeignKey(d => d.Borrowid)
                .HasConstraintName("record_ibfk_1");
                entity.Property(e => e.Borrowitem).HasColumnName("borrowitem");

            entity.HasOne(e => e.BorrowitemNavigation)
                .WithMany()
                .HasForeignKey(e => e.Borrowitem)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasMany(e => e.RecordItems)
                .WithOne(e => e.Record)
                .HasForeignKey(e => e.RecordId)
                .HasConstraintName("record_items_ibfk_1"); 
        });

        modelBuilder.Entity<Report>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("report");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.Avr)
                .HasColumnType("int(11)")
                .HasColumnName("avr");
            entity.Property(e => e.Camera)
                .HasColumnType("int(11)")
                .HasColumnName("camera");
            entity.Property(e => e.Cpufans)
                .HasColumnType("int(11)")
                .HasColumnName("cpufans");
            entity.Property(e => e.Keyboard)
                .HasColumnType("int(11)")
                .HasColumnName("keyboard");
            entity.Property(e => e.Monitor)
                .HasColumnType("int(11)")
                .HasColumnName("monitor");
            entity.Property(e => e.Mouse)
                .HasColumnType("int(11)")
                .HasColumnName("mouse");
            entity.Property(e => e.NucOrIntel)
                .HasColumnType("int(11)")
                .HasColumnName("nuc_or_intel");
            entity.Property(e => e.Powercord)
                .HasColumnType("int(11)")
                .HasColumnName("powercord");
            entity.Property(e => e.Powersupply)
                .HasColumnType("int(11)")
                .HasColumnName("powersupply");
            entity.Property(e => e.Room)
                .HasColumnType("int(11)")
                .HasColumnName("room");
            entity.Property(e => e.Router)
                .HasColumnType("int(11)")
                .HasColumnName("router");
            entity.Property(e => e.Speaker)
                .HasColumnType("int(11)")
                .HasColumnName("speaker");
            entity.Property(e => e.Switch)
                .HasColumnType("int(11)")
                .HasColumnName("switch");
            entity.Property(e => e.Unit)
                .HasColumnType("int(11)")
                .HasColumnName("unit");
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("room");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.Name)
                .HasMaxLength(255)
                .HasColumnName("name");
        });

        modelBuilder.Entity<Status>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("status");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.Status1)
                .HasMaxLength(255)
                .HasColumnName("status");
        });

        modelBuilder.Entity<Studentinfo>(entity =>
        {
            entity.HasKey(e => e.Studentid).HasName("PRIMARY");

            entity.ToTable("studentinfo");

            entity.HasIndex(e => e.Yearandsection, "fk_yearsec");

            entity.Property(e => e.Studentid)
                .ValueGeneratedNever()
                .HasColumnType("int(11)")
                .HasColumnName("studentid");
            entity.Property(e => e.Email)
                .HasMaxLength(255)
                .HasColumnName("email");
            entity.Property(e => e.Mobilenum)
                .HasMaxLength(20)
                .HasColumnName("mobilenum");
            entity.Property(e => e.Studentfname)
                .HasMaxLength(255)
                .HasColumnName("studentfname");
            entity.Property(e => e.Studentlname)
                .HasMaxLength(255)
                .HasColumnName("studentlname");
            entity.Property(e => e.Studentmname)
                .HasMaxLength(255)
                .HasColumnName("studentmname");
            entity.Property(e => e.Yearandsection)
                .HasColumnType("int(10)")
                .HasColumnName("yearandsection");

            entity.HasOne(d => d.YearandsectionNavigation).WithMany(p => p.Studentinfos)
                .HasForeignKey(d => d.Yearandsection)
                .HasConstraintName("fk_yearsec");
        });

        modelBuilder.Entity<TemplateNewAsset>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("template_new_assets");

            entity.HasIndex(e => e.StatusId, "status_id");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.From)
                .HasColumnType("int(11)")
                .HasColumnName("from");
            entity.Property(e => e.Locid)
                .HasColumnType("int(11)")
                .HasColumnName("locid");
            entity.Property(e => e.Serialno)
                .HasMaxLength(255)
                .HasColumnName("serialno");
            entity.Property(e => e.StatusId)
                .HasColumnType("int(11)")
                .HasColumnName("status_id");
            entity.Property(e => e.Tag)
                .HasMaxLength(255)
                .HasColumnName("tag");

            entity.HasOne(d => d.Status).WithMany(p => p.TemplateNewAssets)
                .HasForeignKey(d => d.StatusId)
                .HasConstraintName("template_new_assets_ibfk_1");
        });

        modelBuilder.Entity<TypePeri>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("type_peri");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.Type)
                .HasMaxLength(255)
                .HasColumnName("type");
            entity.Property(e => e.DisplayName)
                .HasMaxLength(255)
                .HasColumnName("display_name");
        });

        modelBuilder.Entity<Unit>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("units");

            entity.HasIndex(e => e.Sysunitid, "sysunit_id");

            entity.HasIndex(e => e.From, "from");

            entity.HasIndex(e => e.KeyboardId, "keyboard_id");

            entity.HasIndex(e => e.Locid, "locid");

            entity.HasIndex(e => e.MonitorId, "monitor_id");

            entity.HasIndex(e => e.MouseId, "mouse_id");

            entity.HasIndex(e => e.PeriId, "peri_id");

            entity.HasIndex(e => e.StatusId, "status_id");

            entity.Property(e => e.Id)
                .HasColumnType("int(11)")
                .HasColumnName("id");
            entity.Property(e => e.From)
                .HasColumnType("int(11)")
                .HasColumnName("from");
            entity.Property(e => e.Sysunitid)     
                .HasColumnType("int(11)")
                .HasColumnName("sysunit_id");
            entity.Property(e => e.KeyboardId)
                .HasColumnType("int(11)")
                .HasColumnName("keyboard_id");
            entity.Property(e => e.Locid)
                .HasColumnType("int(11)")
                .HasColumnName("locid");
            entity.Property(e => e.MonitorId)
                .HasColumnType("int(11)")
                .HasColumnName("monitor_id");
            entity.Property(e => e.MouseId)
                .HasColumnType("int(11)")
                .HasColumnName("mouse_id");
            entity.Property(e => e.PeriId)
                .HasColumnType("int(11)")
                .HasColumnName("peri_id");
            entity.Property(e => e.StatusId)
                .HasColumnType("int(11)")
                .HasColumnName("status_id");
            entity.Property(e => e.Tag)
                .HasMaxLength(255)
                .HasColumnName("tag");
            entity.HasOne(d => d.FromNavigation).WithMany(p => p.Units)
                .HasForeignKey(d => d.From)
                .HasConstraintName("units_ibfk_7");

            entity.HasOne(d => d.Keyboard).WithMany(p => p.Units)
                .HasForeignKey(d => d.KeyboardId)
                .HasConstraintName("units_ibfk_2");
            entity.HasOne(d => d.Status).WithMany(p => p.Units)
                .HasForeignKey(d => d.StatusId)
                .HasConstraintName("units_ibfk_status");
            entity.HasOne(d => d.Loc).WithMany(p => p.Units)
                .HasForeignKey(d => d.Locid)
                .HasConstraintName("units_ibfk_6");

            entity.HasOne(d => d.Monitor).WithMany(p => p.Units)
                .HasForeignKey(d => d.MonitorId)
                .HasConstraintName("units_ibfk_1");

            entity.HasOne(d => d.Mouse).WithMany(p => p.Units)
                .HasForeignKey(d => d.MouseId)
                .HasConstraintName("units_ibfk_3");

            entity.HasOne(d => d.Peri).WithMany(p => p.Units)
                .HasForeignKey(d => d.PeriId)
                .HasConstraintName("units_ibfk_5");
            entity.HasOne(d => d.Sysunit).WithMany(p => p.Units)
                .HasForeignKey(d => d.Sysunitid)
                .HasConstraintName("units_ibfk_sysunit");
        });

        modelBuilder.Entity<Yand>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("yands");

            entity.Property(e => e.Id)
                .HasColumnType("int(10)")
                .HasColumnName("id");
            entity.Property(e => e.Yearandsection)
                .HasMaxLength(50)
                .HasColumnName("yearandsection");
        });
        modelBuilder.Entity<RecordItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("record_items");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.RecordId).HasColumnName("record_id");
            entity.Property(e => e.TableName).HasColumnName("table_name");
            entity.Property(e => e.ItemId).HasColumnName("item_id");
            entity.Property(e => e.Tag).HasColumnName("tag");   // ADD THIS
        
            entity.HasOne(e => e.Record)
                  .WithMany(r => r.RecordItems)
                  .HasForeignKey(e => e.RecordId);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);

}
