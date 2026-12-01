using System;
using System.Collections.Generic;
using HRSystem.Infrastructure.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace HRSystem.Infrastructure.Data;

public partial class AradositeDbContext : DbContext
{
    public AradositeDbContext(DbContextOptions<AradositeDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<EmpOfficialVac> EmpOfficialVacs { get; set; }

    public virtual DbSet<EmpSalary> EmpSalaries { get; set; }

    public virtual DbSet<EmpVacBalance> EmpVacBalances { get; set; }

    public virtual DbSet<IntranetDegree> IntranetDegrees { get; set; }

    public virtual DbSet<IntranetDept> IntranetDepts { get; set; }

    public virtual DbSet<IntranetEmpStatus> IntranetEmpStatuses { get; set; }

    public virtual DbSet<IntranetEmployee> IntranetEmployees { get; set; }

    public virtual DbSet<IntranetPermission> IntranetPermissions { get; set; }

    public virtual DbSet<IntranetPermissionsPage> IntranetPermissionsPages { get; set; }

    public virtual DbSet<IntranetPermissionsUser> IntranetPermissionsUsers { get; set; }

    public virtual DbSet<IntranetQualification> IntranetQualifications { get; set; }

    public virtual DbSet<IntranetTitle> IntranetTitles { get; set; }

    public virtual DbSet<IntranetWorkType> IntranetWorkTypes { get; set; }

    public virtual DbSet<TblEmpVac> TblEmpVacs { get; set; }

    public virtual DbSet<TblLate> TblLates { get; set; }

    public virtual DbSet<TblMission> TblMissions { get; set; }

    public virtual DbSet<TblMonthlySalaryList> TblMonthlySalaryLists { get; set; }

    public virtual DbSet<TblRequest> TblRequests { get; set; }

    public virtual DbSet<TblVacType> TblVacTypes { get; set; }
    public virtual DbSet<TblSecurityTransactionsLog> TblSecurityTransactionsLogs  { get; set; }
    public virtual DbSet<TblTransaction> TblTransactions { get; set; }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.UseCollation("SQL_Latin1_General_CP1256_CI_AS");

        modelBuilder.Entity<EmpOfficialVac>(entity =>
        {
            entity.HasKey(e => e.OfficialVacId);

            entity.ToTable("EmpOfficialVac");

            entity.Property(e => e.OfficialVacId).HasColumnName("OfficialVacID");
            entity.Property(e => e.CompanyId).HasColumnName("CompanyID");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.EndDate)
                .HasMaxLength(10)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.StartDate)
                .HasMaxLength(10)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.VacYear)
                .HasMaxLength(10)
                .IsUnicode(false)
                .IsFixedLength();
        });

        modelBuilder.Entity<TblSecurityTransactionsLog>(entity =>
        {
            entity.HasNoKey();

            entity.ToTable("tblSecurityTransactionsLog");

            entity.Property(e => e.TransId)
                .ValueGeneratedOnAdd()
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("Trans_ID");

            entity.Property(e => e.EmpCode)
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("EMP_CODE");

            entity.Property(e => e.Date)
                .HasMaxLength(10);

            entity.Property(e => e.Time)
                .HasMaxLength(8);

            entity.Property(e => e.ActionType)
                .HasMaxLength(25)
                .HasColumnName("Action_Type");

            entity.Property(e => e.ReaderId)
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("Reader_ID");

            entity.Property(e => e.Ui)
                .HasColumnName("UI");

            entity.Property(e => e.Ip)
                .HasMaxLength(50)
                .HasColumnName("IP");

            entity.Property(e => e.Logtype)
                .HasMaxLength(500)
                .HasColumnName("logtype");

            entity.Property(e => e.VehicleType)
                .HasColumnName("VehicleType");
        });

        modelBuilder.Entity<TblTransaction>(entity =>
        {
            entity.HasKey(e => e.TransId);

            entity.ToTable("tblTransactions");

            entity.Property(e => e.TransId)
                .HasColumnName("Trans_ID");

            entity.Property(e => e.EmpCode)
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("EMP_CODE");

            entity.Property(e => e.Date)
                .HasMaxLength(10)
                .IsUnicode(false)
                .IsFixedLength();

            entity.Property(e => e.Time)
                .HasMaxLength(10)
                .IsUnicode(false)
                .IsFixedLength();

            entity.Property(e => e.ActionType)
                .HasMaxLength(10)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("Action_Type");

            entity.Property(e => e.ReaderId)
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("Reader_ID");

            entity.Property(e => e.Ui)
                .HasColumnName("UI");

            entity.Property(e => e.ActionType2)
                .HasMaxLength(10)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("Action_Type2");

            entity.Property(e => e.InegartionStatus)
                .HasColumnName("InegartionStatus");
        });




        modelBuilder.Entity<EmpSalary>(entity =>
        {
            entity.ToTable("EmpSalary", tb =>
                {
                    tb.HasTrigger("CalacInserted");
                    tb.HasTrigger("Calacupdated");
                });

            entity.HasIndex(e => e.MonthsId, "IX_FK_EmpSalaryMonths");

            entity.HasIndex(e => e.YearsId, "IX_FK_EmpSalaryYears");

            entity.HasIndex(e => e.Empcode, "IX_FK_EmpSalary_IntranetEmployees");

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Absance)
                .HasColumnType("decimal(19, 2)")
                .HasColumnName("absance");
            entity.Property(e => e.AccountNo)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.CurrencyId).HasColumnName("CurrencyID");
            entity.Property(e => e.Empcode).HasColumnName("empcode");
            entity.Property(e => e.F1).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F10).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F11).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F121).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F122).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F123).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F13).HasColumnType("decimal(19, 4)");
            entity.Property(e => e.F14).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F15).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F2).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F2updated).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F3).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F4).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F5).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F6).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F7).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F81).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F82).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F83).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.F9).HasColumnType("decimal(19, 2)");
            entity.Property(e => e.Late)
                .HasColumnType("decimal(19, 2)")
                .HasColumnName("late");
            entity.Property(e => e.MonthsId).HasColumnName("Months_Id");
            entity.Property(e => e.Notes)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.StatusId).HasColumnName("StatusID");
            entity.Property(e => e.YearsId).HasColumnName("Years_Id");
        });

        modelBuilder.Entity<EmpVacBalance>(entity =>
        {
            entity.ToTable("EmpVacBalance");

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.EmpCode).HasColumnName("Emp_Code");
            entity.Property(e => e.VacType).HasColumnName("Vac_Type");
        });

        modelBuilder.Entity<IntranetDegree>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("IntranetDegree");

            entity.Property(e => e.Active).HasMaxLength(50);
            entity.Property(e => e.CompanyId).HasColumnName("CompanyID");
            entity.Property(e => e.DegreeId).HasColumnName("DegreeID");
            entity.Property(e => e.DegreeLable).HasMaxLength(255);
        });

        modelBuilder.Entity<IntranetDept>(entity =>
        {
            entity.HasKey(e => e.DeptId);

            entity.Property(e => e.DeptId)
                .ValueGeneratedNever()
                .HasColumnName("DeptID");
            entity.Property(e => e.Active).HasMaxLength(50);
            entity.Property(e => e.AltMgrId1).HasColumnName("AltMgrID1");
            entity.Property(e => e.AltMgrId2).HasColumnName("AltMgrID2");
            entity.Property(e => e.AltMgrId3).HasColumnName("AltMgrID3");
            entity.Property(e => e.CombinedRevenues)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasDefaultValue("N")
                .IsFixedLength();
            entity.Property(e => e.CompanyId)
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("CompanyID");
            entity.Property(e => e.DeptNameConf).HasMaxLength(50);
            entity.Property(e => e.EventFlag)
                .HasMaxLength(1)
                .IsFixedLength();
            entity.Property(e => e.Istraining).HasColumnName("ISTraining");
            entity.Property(e => e.ManagerId)
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("ManagerID");
            entity.Property(e => e.ParentId).HasColumnName("ParentID");
        });

        modelBuilder.Entity<IntranetEmpStatus>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("IntranetEmpStatus");

            entity.Property(e => e.Active).HasMaxLength(50);
            entity.Property(e => e.CompanyId).HasColumnName("CompanyID");
            entity.Property(e => e.EmpStatusId).HasColumnName("EmpStatusID");
            entity.Property(e => e.EmpStatusLable).HasMaxLength(100);
            entity.Property(e => e.MenuDisplay)
                .HasMaxLength(1)
                .IsFixedLength();
        });

        modelBuilder.Entity<IntranetEmployee>(entity =>
        {
            entity.HasKey(e => e.Empcode);

            entity.ToTable(tb => tb.HasTrigger("UpdateUsersSectionAfterUpdateDepartment"));

            entity.Property(e => e.Empcode)
                .ValueGeneratedNever()
                .HasColumnName("EMPCODE");
            entity.Property(e => e.AccountNo)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Active)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.AddDay).HasDefaultValue(0);
            entity.Property(e => e.AddMonth).HasDefaultValue(0);
            entity.Property(e => e.AddYear).HasDefaultValue(0);
            entity.Property(e => e.AddedBy).HasMaxLength(50);
            entity.Property(e => e.Address).HasMaxLength(255);
            entity.Property(e => e.BasicSalary)
                .HasMaxLength(250)
                .IsUnicode(false);
            entity.Property(e => e.BirthCertificateImg).HasMaxLength(255);
            entity.Property(e => e.BirthPlace).HasMaxLength(255);
            entity.Property(e => e.Birthdate).HasColumnType("datetime");
            entity.Property(e => e.CanSign)
                .HasMaxLength(1)
                .IsFixedLength();
            entity.Property(e => e.CarLicImg).HasMaxLength(255);
            entity.Property(e => e.CompanyId).HasColumnName("CompanyID");
            entity.Property(e => e.ContractDate).HasColumnType("datetime");
            entity.Property(e => e.ContractImg).HasMaxLength(255);
            entity.Property(e => e.CostOflivingallowence)
                .HasMaxLength(250)
                .IsUnicode(false);
            entity.Property(e => e.CostofLiving)
                .HasMaxLength(250)
                .IsUnicode(false);
            entity.Property(e => e.CriminalRecordImg).HasMaxLength(255);
            entity.Property(e => e.CurrId).HasColumnName("CurrID");
            entity.Property(e => e.Cv)
                .HasMaxLength(255)
                .HasColumnName("CV");
            entity.Property(e => e.DegreeDescription).HasMaxLength(200);
            entity.Property(e => e.DegreeImg).HasMaxLength(150);
            entity.Property(e => e.DeptId).HasColumnName("DeptID");
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.EmpDeptType).HasMaxLength(50);
            entity.Property(e => e.EmpId).HasColumnName("EmpID");
            entity.Property(e => e.EmpStatusId).HasColumnName("EmpStatusID");
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.EnrollmentDate).HasColumnType("datetime");
            entity.Property(e => e.EnrollmentImg).HasMaxLength(255);
            entity.Property(e => e.Ext)
                .HasMaxLength(100)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.Fullname)
                .HasMaxLength(255)
                .HasColumnName("FULLNAME");
            entity.Property(e => e.HomeTelephone)
                .HasMaxLength(100)
                .IsFixedLength();
            entity.Property(e => e.IsLogin)
                .HasMaxLength(1)
                .IsFixedLength();
            entity.Property(e => e.IsnotDublicated).HasColumnName("isnotDublicated");
            entity.Property(e => e.Isovertime)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("isovertime");
            entity.Property(e => e.JobId).HasColumnName("JobID");
            entity.Property(e => e.LateId).HasColumnName("LateID");
            entity.Property(e => e.Lateallowance).HasColumnName("lateallowance");
            entity.Property(e => e.MaxOverEarlyTime).HasColumnName("MaxOverEarlyTIme");
            entity.Property(e => e.MedicalExaminationCertImg).HasMaxLength(255);
            entity.Property(e => e.MilitaryCertificateImg).HasMaxLength(255);
            entity.Property(e => e.MobilePhone)
                .HasMaxLength(100)
                .IsFixedLength();
            entity.Property(e => e.MotherName).HasMaxLength(255);
            entity.Property(e => e.NationalityId).HasColumnName("NationalityID");
            entity.Property(e => e.Nickname).HasMaxLength(100);
            entity.Property(e => e.PassportImg).HasMaxLength(255);
            entity.Property(e => e.PassportNum).HasMaxLength(255);
            entity.Property(e => e.Password).HasMaxLength(50);
            entity.Property(e => e.Permission).HasMaxLength(500);
            entity.Property(e => e.PersonalIdimg)
                .HasMaxLength(255)
                .HasColumnName("PersonalIDImg");
            entity.Property(e => e.PersonalIdnum)
                .HasMaxLength(255)
                .HasColumnName("PersonalIDNum");
            entity.Property(e => e.Picture).HasMaxLength(100);
            entity.Property(e => e.PrevAddress).HasMaxLength(255);
            entity.Property(e => e.ResignDate).HasColumnType("datetime");
            entity.Property(e => e.SalLstId).HasColumnName("SalLstID");
            entity.Property(e => e.SectionId).HasColumnName("SectionID");
            entity.Property(e => e.ShowInReport)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasDefaultValue("Y")
                .IsFixedLength();
            entity.Property(e => e.SocialStatusImg).HasMaxLength(255);
            entity.Property(e => e.Tcpermission)
                .HasMaxLength(50)
                .HasColumnName("TCPermission");
            entity.Property(e => e.TitleId).HasColumnName("TitleID");
            entity.Property(e => e.Wifename).HasMaxLength(255);
            entity.Property(e => e.WorkTypeId).HasColumnName("WorkTypeID");
        });

        modelBuilder.Entity<IntranetPermission>(entity =>
        {
            entity.HasNoKey();

            entity.Property(e => e.Active).HasMaxLength(50);
            entity.Property(e => e.AdminLevelId)
                .ValueGeneratedOnAdd()
                .HasColumnName("AdminLevelID");
            entity.Property(e => e.AdminLevelLable).HasMaxLength(500);
            entity.Property(e => e.AdminLevelLetter).HasMaxLength(50);
            entity.Property(e => e.CompanyId)
                .HasDefaultValue(1)
                .HasColumnName("CompanyID");
            entity.Property(e => e.PageInitial).HasMaxLength(255);
            entity.Property(e => e.ParentId).HasColumnName("ParentID");
            entity.Property(e => e.PermIcon)
                .HasMaxLength(20)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.PermType)
                .HasMaxLength(50)
                .HasDefaultValue("G");
        });

        modelBuilder.Entity<IntranetPermissionsPage>(entity =>
        {
            entity.HasNoKey();

            entity.Property(e => e.Active)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasDefaultValue("Y")
                .IsFixedLength();
            entity.Property(e => e.PageIcon)
                .HasMaxLength(50)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.PageId)
                .ValueGeneratedOnAdd()
                .HasColumnName("PageID");
            entity.Property(e => e.PermissionId).HasColumnName("PermissionID");
        });

        modelBuilder.Entity<IntranetPermissionsUser>(entity =>
        {
            entity.HasNoKey();

            entity.Property(e => e.IntranetPermissionsId).HasColumnName("IntranetPermissionsID");
            entity.Property(e => e.UserId).HasColumnName("UserID");
        });

        modelBuilder.Entity<IntranetQualification>(entity =>
        {
            entity.ToTable("IntranetQualification");

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Active)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasDefaultValue("Y")
                .IsFixedLength();
            entity.Property(e => e.CertCopy).HasMaxLength(255);
            entity.Property(e => e.DegreeDate).HasColumnType("datetime");
            entity.Property(e => e.DegreeId).HasColumnName("DegreeID");
            entity.Property(e => e.DegreeValue).HasMaxLength(255);
            entity.Property(e => e.EmpCode).HasColumnName("Emp_Code");
            entity.Property(e => e.Institution)
                .HasMaxLength(255)
                .HasColumnName("institution");
        });

        modelBuilder.Entity<IntranetTitle>(entity =>
        {
            entity.HasNoKey();

            entity.Property(e => e.Active).HasMaxLength(50);
            entity.Property(e => e.CompanyId).HasColumnName("CompanyID");
            entity.Property(e => e.TitleId).HasColumnName("TitleID");
            entity.Property(e => e.TitleLable).HasMaxLength(255);
            entity.Property(e => e.TitleShort).HasMaxLength(50);
        });

        modelBuilder.Entity<IntranetWorkType>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("IntranetWorkType");

            entity.Property(e => e.Active).HasMaxLength(50);
            entity.Property(e => e.CompanyId).HasColumnName("CompanyID");
            entity.Property(e => e.SalaryName).HasMaxLength(50);
            entity.Property(e => e.WorkTypeId).HasColumnName("WorkTypeID");
            entity.Property(e => e.WorkTypeLable).HasMaxLength(100);
        });

        modelBuilder.Entity<TblEmpVac>(entity =>
        {
            entity.HasKey(e => e.VacId);

            entity.ToTable("tblEmp_Vac");

            entity.Property(e => e.VacId)
                .ValueGeneratedOnAdd()
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("VAC_ID");
            entity.Property(e => e.AlterEmpId).HasColumnName("AlterEmpID");
            entity.Property(e => e.EmpCode)
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("EMP_CODE");
            entity.Property(e => e.EndDate).HasMaxLength(10);
            entity.Property(e => e.Guid)
                .HasMaxLength(38)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.MgrId).HasColumnName("MgrID");
            entity.Property(e => e.Notes).HasMaxLength(255);
            entity.Property(e => e.ReqDate).HasColumnType("datetime");
            entity.Property(e => e.StartDate).HasMaxLength(10);
            entity.Property(e => e.VacType)
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("VAC_TYPE");
        });

        modelBuilder.Entity<TblLate>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("tblLate");

            entity.Property(e => e.AllowablePeriod)
                .HasMaxLength(8)
                .HasColumnName("Allowable_Period");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.LateId).HasColumnName("Late_id");
            entity.Property(e => e.Rate).HasColumnName("rate");
            entity.Property(e => e.SubtractPeriod).HasMaxLength(8);
        });

        modelBuilder.Entity<TblMission>(entity =>
        {
            entity.ToTable("tblMissions");
            entity.HasKey(e => e.MissionId);

            // Primary Key & Employee
            entity.Property(e => e.MissionId)
                .HasColumnName("Mission_Id")
                .HasColumnType("numeric(18, 0)")
                .ValueGeneratedOnAdd();

            entity.Property(e => e.EmpCode)
                .HasColumnName("EMP_CODE")
                .HasColumnType("numeric(18, 0)");

            // Details
            entity.Property(e => e.Description)
                .HasColumnName("Description")
                .HasMaxLength(255);

            entity.Property(e => e.Notes)
                .HasColumnName("Notes")
                .HasMaxLength(255);

            // Schedule
            entity.Property(e => e.StartDate)
                .HasColumnName("StartDate")
                .HasMaxLength(10);

            entity.Property(e => e.StartTime)
                .HasColumnName("StartTime")
                .HasMaxLength(8);

            entity.Property(e => e.EndDate)
                .HasColumnName("EndDate")
                .HasMaxLength(10);

            entity.Property(e => e.EndTime)
                .HasColumnName("EndTime")
                .HasMaxLength(8);

            // Status, Approvals & Audit
            entity.Property(e => e.Status)
                .HasColumnName("Status")
                .HasMaxLength(1)
                .IsFixedLength();

            entity.Property(e => e.MgrConfirm)
                .HasColumnName("MgrConfirm");

            entity.Property(e => e.AltEmpConfirm)
                .HasColumnName("AltEmpConfirm");

            entity.Property(e => e.MgrId)
                .HasColumnName("MgrId");

            entity.Property(e => e.AddBy)
                .HasColumnName("AddBy");
        });
        modelBuilder.Entity<TblMonthlySalaryList>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_tblMontlySalaryList");

            entity.ToTable("tblMonthlySalaryList");

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Details)
                .HasColumnType("ntext")
                .HasColumnName("details");
            entity.Property(e => e.Edate)
                .HasMaxLength(10)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("edate");
            entity.Property(e => e.ListId).HasColumnName("ListID");
            entity.Property(e => e.MonthId).HasColumnName("MonthID");
            entity.Property(e => e.Sdate)
                .HasMaxLength(10)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("sdate");
            entity.Property(e => e.StatusId)
                .HasDefaultValue(0)
                .HasColumnName("StatusID");
            entity.Property(e => e.YearId).HasColumnName("YearID");
        });

        modelBuilder.Entity<TblRequest>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("tblRequests");

            entity.Property(e => e.Comments).HasMaxLength(255);
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.EmpCode)
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("EMP_CODE");
            entity.Property(e => e.EndDate).HasMaxLength(10);
            entity.Property(e => e.EndTime).HasMaxLength(8);
            entity.Property(e => e.ReqId)
                .ValueGeneratedOnAdd()
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("Req_Id");
            entity.Property(e => e.StartDate).HasMaxLength(10);
            entity.Property(e => e.StartTime).HasMaxLength(8);
            entity.Property(e => e.Status)
                .HasMaxLength(1)
                .IsFixedLength();


            entity.Property(e => e.MgrId)
    .HasColumnName("MgrId");
        });

        modelBuilder.Entity<TblVacType>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("tblVac_Type");

            entity.Property(e => e.BalanceView)
                .HasMaxLength(1)
                .IsFixedLength();
            entity.Property(e => e.DeptId)
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("Dept_ID");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.SexRestriction).HasColumnName("Sex_Restriction");
            entity.Property(e => e.TypeId)
                .HasColumnType("numeric(18, 0)")
                .HasColumnName("TYPE_ID");
            entity.Property(e => e.VacCat).HasColumnName("Vac_Cat");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
