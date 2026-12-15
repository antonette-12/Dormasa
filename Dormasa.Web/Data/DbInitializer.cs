using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Web.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(ApplicationDbContext db, IAuthService authService)
        {
            await db.Database.MigrateAsync();

            if (!await db.Users.AnyAsync())
            {
                var demoUsers = new List<AppUser>
                {
                    new AppUser
                    {
                        FullName = "Juan Dela Cruz",
                        Email = "student@school.edu",
                        MobileNumber = "0917 100 2000",
                        PasswordHash = authService.HashPassword("Dormasa@123"),
                        Role = "Student",
                        IsIdVerified = true,
                        AccountStatus = "Active"
                    },
                    new AppUser
                    {
                        FullName = "Maria Santos",
                        Email = "landlord@dormasa.ph",
                        MobileNumber = "0917 300 4000",
                        PasswordHash = authService.HashPassword("Dormasa@123"),
                        Role = "Landlord",
                        IsIdVerified = true,
                        AccountStatus = "Active"
                    }
                };

                db.Users.AddRange(demoUsers);
                await db.SaveChangesAsync();
            }

            if (!await db.Universities.AnyAsync())
            {
                AppUser landlord = await db.Users
                    .FirstOrDefaultAsync(u => u.Role == "Landlord")
                    ?? await db.Users.FirstAsync();

                var pup = new University
                {
                    Name = "Polytechnic University of the Philippines - Sta. Mesa",
                    ShortName = "PUP Sta. Mesa",
                    Area = "Sta. Mesa, Manila",
                    Latitude = 14.5979,
                    Longitude = 121.0108
                };

                var ust = new University
                {
                    Name = "University of Santo Tomas",
                    ShortName = "UST España",
                    Area = "Sampaloc, Manila",
                    Latitude = 14.6098,
                    Longitude = 120.9896
                };

                var upd = new University
                {
                    Name = "University of the Philippines Diliman",
                    ShortName = "UP Diliman",
                    Area = "Diliman, Quezon City",
                    Latitude = 14.6537,
                    Longitude = 121.0685
                };

                db.Universities.AddRange(pup, ust, upd);
                await db.SaveChangesAsync();

                var listings = new List<Accommodation>
                {
                    new Accommodation
                    {
                        UniversityId = pup.Id,
                        LandlordId = landlord.Id,
                        Title = "Mabini Bedspaces",
                        AccommodationType = "Bedspace",
                        DormType = "Male-only",
                        RoomType = "Shared",
                        MonthlyRent = 2800m,
                        DistanceMeters = 400,
                        Address = "Mabini St., Sta. Mesa, Manila",
                        Description = "Budget-friendly shared bedspace near PUP Main Gate with individual lockers, study desks, Wi-Fi, and 24/7 CCTV.",
                        AverageRating = 4.6m,
                        ReviewCount = 38,
                        IsTopRated = true,
                        AvailableSlots = 4,
                        TotalSlots = 16,
                        RoomCapacityLabel = "Shared, 4 per room",
                        DepositTerms = "1 month",
                        AdvancePaymentTerms = "1 month",
                        AmenitiesCsv = "Free Wi-Fi,Study area,CCTV and guard,Water included",
                        PhotoCount = 5,
                        ListingStatus = "Active",
                        IsActive = true
                    },
                    new Accommodation
                    {
                        UniversityId = pup.Id,
                        LandlordId = landlord.Id,
                        Title = "Sampaguita Dorm",
                        AccommodationType = "Dorm",
                        DormType = "Female-only",
                        RoomType = "Shared",
                        MonthlyRent = 4500m,
                        DistanceMeters = 250,
                        Address = "Teresa St., Sta. Mesa, Manila",
                        Description = "A female-only dormitory a short walk from campus, with shared rooms for four, a study area and a guard on duty. The landlord lives nearby and responds to repair requests.",
                        AverageRating = 4.8m,
                        ReviewCount = 52,
                        IsTopRated = true,
                        AvailableSlots = 3,
                        TotalSlots = 12,
                        RoomCapacityLabel = "Shared, 4 per room",
                        DepositTerms = "1 month",
                        AdvancePaymentTerms = "1 month",
                        AmenitiesCsv = "Free Wi-Fi,Laundry area,Study area,CCTV and guard,Shared kitchen,Water included",
                        PhotoCount = 6,
                        ListingStatus = "Active",
                        IsActive = true
                    },
                    new Accommodation
                    {
                        UniversityId = pup.Id,
                        LandlordId = landlord.Id,
                        Title = "Narra Apartments",
                        AccommodationType = "Apartment",
                        DormType = "Co-ed",
                        RoomType = "Private",
                        MonthlyRent = 8000m,
                        DistanceMeters = 600,
                        Address = "Pureza St., Sta. Mesa, Manila",
                        Description = "Private studio apartment near LRT-2 Pureza and PUP with own bathroom, kitchenette, and sub-metered utilities.",
                        AverageRating = 4.4m,
                        ReviewCount = 19,
                        IsTopRated = false,
                        AvailableSlots = 2,
                        TotalSlots = 8,
                        RoomCapacityLabel = "Private, 1–2 per unit",
                        DepositTerms = "2 months",
                        AdvancePaymentTerms = "1 month",
                        AmenitiesCsv = "Free Wi-Fi,CCTV and guard,Air conditioning,Parking",
                        PhotoCount = 6,
                        ListingStatus = "Active",
                        IsActive = true
                    },
                    new Accommodation
                    {
                        UniversityId = pup.Id,
                        LandlordId = landlord.Id,
                        Title = "Kalayaan Dorm",
                        AccommodationType = "Dorm",
                        DormType = "Co-ed",
                        RoomType = "Shared",
                        MonthlyRent = 3900m,
                        DistanceMeters = 900,
                        Address = "Altura St., Sta. Mesa, Manila",
                        Description = "Spacious co-ed student dormitory with separated male and female wings, common study lounge, and laundry area.",
                        AverageRating = 4.1m,
                        ReviewCount = 7,
                        IsTopRated = false,
                        AvailableSlots = 5,
                        TotalSlots = 20,
                        RoomCapacityLabel = "Shared, 4 per room",
                        DepositTerms = "1 month",
                        AdvancePaymentTerms = "1 month",
                        AmenitiesCsv = "Free Wi-Fi,Laundry area,Study area,CCTV and guard,Shared kitchen,Water included",
                        PhotoCount = 4,
                        ListingStatus = "Active",
                        IsActive = true
                    },
                    new Accommodation
                    {
                        UniversityId = pup.Id,
                        LandlordId = landlord.Id,
                        Title = "Luna Residences",
                        AccommodationType = "Apartment",
                        DormType = "Co-ed",
                        RoomType = "Private",
                        MonthlyRent = 6500m,
                        DistanceMeters = 750,
                        Address = "V. Mapa St., Sta. Mesa, Manila",
                        Description = "Quiet private room apartment with air-conditioning, fiber internet, and sub-metered electricity and water.",
                        AverageRating = 4.7m,
                        ReviewCount = 24,
                        IsTopRated = false,
                        AvailableSlots = 2,
                        TotalSlots = 6,
                        RoomCapacityLabel = "Private, solo or duo",
                        DepositTerms = "2 months",
                        AdvancePaymentTerms = "2 months",
                        AmenitiesCsv = "Free Wi-Fi,CCTV and guard,Laundry area,Water included,Air conditioning,Parking",
                        PhotoCount = 6,
                        ListingStatus = "Active",
                        IsActive = true
                    },
                    new Accommodation
                    {
                        UniversityId = pup.Id,
                        LandlordId = landlord.Id,
                        Title = "Rizal Bedspace",
                        AccommodationType = "Bedspace",
                        DormType = "Female-only",
                        RoomType = "Shared",
                        MonthlyRent = 3200m,
                        DistanceMeters = 1100,
                        Address = "Old Sta. Mesa, Manila",
                        Description = "Affordable female bedspace with individual lockers, shared kitchen access, and evening guard duty.",
                        AverageRating = 3.9m,
                        ReviewCount = 11,
                        IsTopRated = false,
                        AvailableSlots = 5,
                        TotalSlots = 10,
                        RoomCapacityLabel = "Shared, 6 per room",
                        DepositTerms = "2 months",
                        AdvancePaymentTerms = "1 month",
                        AmenitiesCsv = "Free Wi-Fi,CCTV and guard,Shared kitchen",
                        PhotoCount = 4,
                        ListingStatus = "Active",
                        IsActive = true
                    },
                    new Accommodation
                    {
                        UniversityId = ust.Id,
                        LandlordId = landlord.Id,
                        Title = "Dapitan Student Suites",
                        AccommodationType = "Dorm",
                        DormType = "Co-ed",
                        RoomType = "Shared",
                        MonthlyRent = 5500m,
                        DistanceMeters = 180,
                        Address = "Dapitan St., Sampaloc, Manila",
                        Description = "Modern student dorm steps away from UST Dapitan Gate with study pods and fiber Wi-Fi.",
                        AverageRating = 4.7m,
                        ReviewCount = 41,
                        IsTopRated = true,
                        AvailableSlots = 3,
                        TotalSlots = 16,
                        RoomCapacityLabel = "Shared, 4 per room",
                        DepositTerms = "1 month",
                        AdvancePaymentTerms = "1 month",
                        AmenitiesCsv = "Free Wi-Fi,Study area,Air conditioning,CCTV and guard,Laundry area",
                        PhotoCount = 6,
                        ListingStatus = "Active",
                        IsActive = true
                    },
                    new Accommodation
                    {
                        UniversityId = upd.Id,
                        LandlordId = landlord.Id,
                        Title = "Katipunan Study Loft",
                        AccommodationType = "Apartment",
                        DormType = "Co-ed",
                        RoomType = "Private",
                        MonthlyRent = 7800m,
                        DistanceMeters = 500,
                        Address = "Katipunan Ave., Quezon City",
                        Description = "Bright private studio near UP Diliman with high-speed fiber internet and 24-hour guard.",
                        AverageRating = 4.6m,
                        ReviewCount = 29,
                        IsTopRated = true,
                        AvailableSlots = 2,
                        TotalSlots = 12,
                        RoomCapacityLabel = "Private, solo studio",
                        DepositTerms = "2 months",
                        AdvancePaymentTerms = "1 month",
                        AmenitiesCsv = "Free Wi-Fi,CCTV and guard,Study area,Air conditioning,Parking",
                        PhotoCount = 6,
                        ListingStatus = "Active",
                        IsActive = true
                    }
                };

                db.Accommodations.AddRange(listings);
                await db.SaveChangesAsync();
            }

            if (!await db.Conversations.AnyAsync())
            {
                AppUser? student = await db.Users.FirstOrDefaultAsync(u => u.Email == "student@school.edu")
                    ?? await db.Users.FirstOrDefaultAsync(u => u.Role == "Student");

                if (student != null)
                {
                    string defaultHash = authService.HashPassword("Dormasa@123");

                    AppUser ana = await EnsureUserAsync(db, "Ana R.", "ana.r@dormasa.ph", defaultHash, "Landlord");
                    AppUser rey = await EnsureUserAsync(db, "Rey T.", "rey.t@dormasa.ph", defaultHash, "Landlord");
                    AppUser liza = await EnsureUserAsync(db, "Liza M.", "liza.m@dormasa.ph", defaultHash, "Landlord");

                    Accommodation? sampaguita = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Sampaguita Dorm");
                    Accommodation? mabini = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Mabini Bedspaces");
                    Accommodation? luna = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Luna Residences");

                    if (sampaguita != null && mabini != null && luna != null)
                    {
                        sampaguita.LandlordId = ana.Id;
                        mabini.LandlordId = rey.Id;
                        luna.LandlordId = liza.Id;
                        await db.SaveChangesAsync();

                        DateTime now = DateTime.UtcNow;

                        var threadAna = new Conversation
                        {
                            StudentId = student.Id,
                            LandlordId = ana.Id,
                            AccommodationId = sampaguita.Id,
                            LastMessageAt = now.AddMinutes(-5)
                        };

                        var threadRey = new Conversation
                        {
                            StudentId = student.Id,
                            LandlordId = rey.Id,
                            AccommodationId = mabini.Id,
                            LastMessageAt = now.AddDays(-1)
                        };

                        var threadLiza = new Conversation
                        {
                            StudentId = student.Id,
                            LandlordId = liza.Id,
                            AccommodationId = luna.Id,
                            LastMessageAt = now.AddDays(-3)
                        };

                        db.Conversations.AddRange(threadAna, threadRey, threadLiza);
                        await db.SaveChangesAsync();

                        db.ChatMessages.AddRange(
                            new ChatMessage
                            {
                                ConversationId = threadAna.Id,
                                SenderId = ana.Id,
                                Content = "Hi Juan! Thanks for your interest in Sampaguita Dorm.",
                                DisplayTimeLabel = "10:12 AM",
                                IsRead = true,
                                SentAt = now.AddMinutes(-17)
                            },
                            new ChatMessage
                            {
                                ConversationId = threadAna.Id,
                                SenderId = student.Id,
                                Content = "Hello! Is there still a slot for next semester?",
                                DisplayTimeLabel = "10:15 AM",
                                IsRead = true,
                                SentAt = now.AddMinutes(-14)
                            },
                            new ChatMessage
                            {
                                ConversationId = threadAna.Id,
                                SenderId = ana.Id,
                                Content = "Yes, 3 slots are left in the shared rooms. Would you like to visit this weekend?",
                                DisplayTimeLabel = "10:20 AM",
                                IsRead = false,
                                SentAt = now.AddMinutes(-9)
                            },
                            new ChatMessage
                            {
                                ConversationId = threadAna.Id,
                                SenderId = student.Id,
                                Content = "Yes please. Saturday afternoon works for me.",
                                DisplayTimeLabel = "10:22 AM",
                                IsRead = true,
                                SentAt = now.AddMinutes(-7)
                            },
                            new ChatMessage
                            {
                                ConversationId = threadAna.Id,
                                SenderId = ana.Id,
                                Content = "Great, Saturday at 2 PM. Please bring a valid ID.",
                                DisplayTimeLabel = "10:24 AM",
                                IsRead = false,
                                SentAt = now.AddMinutes(-5)
                            },
                            new ChatMessage
                            {
                                ConversationId = threadRey.Id,
                                SenderId = student.Id,
                                Content = "Hi Sir Rey! Do you still have bedspace slots near PUP?",
                                DisplayTimeLabel = "Yesterday",
                                IsRead = true,
                                SentAt = now.AddDays(-1).AddMinutes(-20)
                            },
                            new ChatMessage
                            {
                                ConversationId = threadRey.Id,
                                SenderId = rey.Id,
                                Content = "The male-only room still has one slot open.",
                                DisplayTimeLabel = "Yesterday",
                                IsRead = true,
                                SentAt = now.AddDays(-1)
                            },
                            new ChatMessage
                            {
                                ConversationId = threadLiza.Id,
                                SenderId = student.Id,
                                Content = "Good day! How much is the monthly rent for the private room?",
                                DisplayTimeLabel = "Mon",
                                IsRead = true,
                                SentAt = now.AddDays(-3).AddMinutes(-15)
                            },
                            new ChatMessage
                            {
                                ConversationId = threadLiza.Id,
                                SenderId = liza.Id,
                                Content = "Thanks for asking! The private room is ₱6,500.",
                                DisplayTimeLabel = "Mon",
                                IsRead = true,
                                SentAt = now.AddDays(-3)
                            });

                        await db.SaveChangesAsync();
                    }
                }
            }

            if (!await db.TenantReviews.AnyAsync())
            {
                Accommodation? sampaguita = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Sampaguita Dorm");
                Accommodation? mabini = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Mabini Bedspaces");
                Accommodation? narra = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Narra Apartments");
                Accommodation? luna = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Luna Residences");

                if (sampaguita != null)
                {
                    sampaguita.Description = "A female-only dormitory a short walk from campus, with shared rooms for four, a study area and a guard on duty. The landlord lives nearby and responds to repair requests.";
                    sampaguita.AvailableSlots = 3;
                    sampaguita.TotalSlots = 12;
                    sampaguita.RoomCapacityLabel = "Shared, 4 per room";
                    sampaguita.DepositTerms = "1 month";
                    sampaguita.AmenitiesCsv = "Free Wi-Fi,Laundry area,Study area,CCTV and guard,Shared kitchen,Water included";
                    sampaguita.PhotoCount = 6;

                    DateTime now = DateTime.UtcNow;

                    db.TenantReviews.AddRange(
                        new TenantReview
                        {
                            AccommodationId = sampaguita.Id,
                            ReviewerName = "Maria S.",
                            StayPeriod = "Stayed Aug 2025 – Jun 2026",
                            ReviewMonthLabel = "Jul 2026",
                            Rating = 5,
                            Comment = "Quiet at night and the owner fixes problems quickly. Walking to campus takes about five minutes.",
                            HelpfulCount = 4,
                            CreatedAt = now.AddDays(-10)
                        },
                        new TenantReview
                        {
                            AccommodationId = sampaguita.Id,
                            ReviewerName = "Jessa L.",
                            StayPeriod = "Stayed Jun 2025 – May 2026",
                            ReviewMonthLabel = "Jun 2026",
                            Rating = 4,
                            Comment = "Clean rooms and a good study area. Water pressure on the top floor can be weak in the morning.",
                            LandlordReply = "Thanks, Jessa. We have had the pump checked.",
                            HelpfulCount = 2,
                            CreatedAt = now.AddDays(-40)
                        },
                        new TenantReview
                        {
                            AccommodationId = sampaguita.Id,
                            ReviewerName = "Carla D.",
                            StayPeriod = "Stayed Aug 2024 – Jun 2025",
                            ReviewMonthLabel = "Jun 2025",
                            Rating = 5,
                            Comment = "Felt safe because of the guard and the curfew. Worth the price so close to school.",
                            HelpfulCount = 6,
                            CreatedAt = now.AddDays(-395)
                        });
                }

                if (mabini != null)
                {
                    mabini.RoomCapacityLabel = "Shared, 4 per room";
                    mabini.TotalSlots = 16;
                    db.TenantReviews.Add(new TenantReview
                    {
                        AccommodationId = mabini.Id,
                        ReviewerName = "Paolo M.",
                        StayPeriod = "Stayed Aug 2025 – Jun 2026",
                        ReviewMonthLabel = "Jul 2026",
                        Rating = 5,
                        Comment = "Very affordable for PUP students and the Wi-Fi is reliable during exam week.",
                        HelpfulCount = 5,
                        CreatedAt = DateTime.UtcNow.AddDays(-15)
                    });
                }

                if (narra != null)
                {
                    narra.RoomCapacityLabel = "Private, 1–2 per unit";
                    narra.TotalSlots = 8;
                }

                if (luna != null)
                {
                    luna.RoomCapacityLabel = "Private, solo or duo";
                    luna.TotalSlots = 6;
                    db.TenantReviews.Add(new TenantReview
                    {
                        AccommodationId = luna.Id,
                        ReviewerName = "Bea R.",
                        StayPeriod = "Stayed Jul 2025 – May 2026",
                        ReviewMonthLabel = "Jun 2026",
                        Rating = 5,
                        Comment = "Peaceful building with clean private rooms and responsive caretaker.",
                        HelpfulCount = 3,
                        CreatedAt = DateTime.UtcNow.AddDays(-25)
                    });
                }

                await db.SaveChangesAsync();
            }

            if (!await db.Accommodations.AnyAsync(a => a.Title == "Sampaguita Annex"))
            {
                string defaultHash = authService.HashPassword("Dormasa@123");
                AppUser ana = await EnsureUserAsync(db, "Ana R.", "ana.r@dormasa.ph", defaultHash, "Landlord");
                AppUser juan = await EnsureUserAsync(db, "Juan Dela Cruz", "student@school.edu", defaultHash, "Student");
                AppUser bea = await EnsureUserAsync(db, "Bea Cruz", "bea.cruz@school.edu", defaultHash, "Student");

                University? pup = await db.Universities.FirstOrDefaultAsync(u => u.ShortName == "PUP Sta. Mesa")
                    ?? await db.Universities.FirstOrDefaultAsync();

                Accommodation? sampaguita = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Sampaguita Dorm");

                if (pup != null && sampaguita != null)
                {
                    sampaguita.LandlordId = ana.Id;
                    sampaguita.ListingStatus = "Active";
                    sampaguita.IsActive = true;

                    var annex = new Accommodation
                    {
                        UniversityId = pup.Id,
                        LandlordId = ana.Id,
                        Title = "Sampaguita Annex",
                        AccommodationType = "Dorm",
                        DormType = "Female-only",
                        RoomType = "Shared",
                        MonthlyRent = 4200m,
                        DistanceMeters = 300,
                        Address = "Teresa Ext., Sta. Mesa, Manila",
                        Description = "Annex building of Sampaguita Dorm with shared 4-bed rooms and study lounge.",
                        AverageRating = 4.5m,
                        ReviewCount = 14,
                        IsTopRated = false,
                        AvailableSlots = 0,
                        TotalSlots = 8,
                        RoomCapacityLabel = "Shared, 4 per room",
                        DepositTerms = "1 month",
                        ListingStatus = "Full",
                        IsActive = false
                    };

                    var narraStudio = new Accommodation
                    {
                        UniversityId = pup.Id,
                        LandlordId = ana.Id,
                        Title = "Narra Studio",
                        AccommodationType = "Apartment",
                        DormType = "Co-ed",
                        RoomType = "Private",
                        MonthlyRent = 8000m,
                        DistanceMeters = 550,
                        Address = "Pureza St., Sta. Mesa, Manila",
                        Description = "Newly renovated private studio unit currently being prepared for listing.",
                        AverageRating = 0m,
                        ReviewCount = 0,
                        IsTopRated = false,
                        AvailableSlots = 0,
                        TotalSlots = 1,
                        RoomCapacityLabel = "Private studio",
                        DepositTerms = "1 month",
                        ListingStatus = "Draft",
                        IsActive = false
                    };

                    db.Accommodations.AddRange(annex, narraStudio);
                    await db.SaveChangesAsync();

                    if (!await db.RentalRequests.AnyAsync(r => r.AccommodationId == sampaguita.Id && r.Status == "Pending"))
                    {
                        db.RentalRequests.Add(new RentalRequest
                        {
                            AccommodationId = sampaguita.Id,
                            StudentId = juan.Id,
                            MoveInLabel = "Jan 2027",
                            Status = "Pending",
                            RequestedAt = DateTime.UtcNow.AddHours(-2)
                        });
                    }

                    bool hasBeaThread = await db.Conversations.AnyAsync(c =>
                        c.StudentId == bea.Id && c.LandlordId == ana.Id && c.AccommodationId == annex.Id);

                    if (!hasBeaThread)
                    {
                        var beaThread = new Conversation
                        {
                            StudentId = bea.Id,
                            LandlordId = ana.Id,
                            AccommodationId = annex.Id,
                            LastMessageAt = DateTime.UtcNow.AddMinutes(-12)
                        };

                        db.Conversations.Add(beaThread);
                        await db.SaveChangesAsync();

                        db.ChatMessages.AddRange(
                            new ChatMessage
                            {
                                ConversationId = beaThread.Id,
                                SenderId = bea.Id,
                                Content = "Hi Ms. Ana! Will any slot open in Sampaguita Annex next term?",
                                DisplayTimeLabel = "9:40 AM",
                                IsRead = false,
                                SentAt = DateTime.UtcNow.AddMinutes(-15)
                            },
                            new ChatMessage
                            {
                                ConversationId = beaThread.Id,
                                SenderId = bea.Id,
                                Content = "I can also join a waitlist if one is available.",
                                DisplayTimeLabel = "9:42 AM",
                                IsRead = false,
                                SentAt = DateTime.UtcNow.AddMinutes(-12)
                            });
                    }

                    await db.SaveChangesAsync();
                }
            }

            if (!await db.Users.AnyAsync(u => u.Role == "Admin"))
            {
                string defaultHash = authService.HashPassword("Dormasa@123");
                DateTime now = DateTime.UtcNow;

                await EnsureUserAsync(db, "Admin Dormasa", "admin@dormasa.ph", defaultHash, "Admin", isVerified: true, mobileNumber: "0917 000 0001");

                List<IdVerification> existingPending = await db.IdVerifications
                    .Include(v => v.User)
                    .Where(v => v.Status == "Pending")
                    .ToListAsync();

                foreach (IdVerification oldRow in existingPending)
                {
                    oldRow.Status = "Approved";
                    oldRow.ReviewedAt = now.AddDays(-5);
                }

                await db.SaveChangesAsync();

                AppUser juanApplicant = await EnsureUserAsync(db, "Juan Diaz", "juan.d@school.edu", defaultHash, "Student", isVerified: false, mobileNumber: "0917 234 5678");
                AppUser carloApplicant = await EnsureUserAsync(db, "Carlo Mendoza", "carlo@email.com", defaultHash, "Landlord", isVerified: false, mobileNumber: "0917 123 4567");
                AppUser beaApplicant = await EnsureUserAsync(db, "Bea Soriano", "bea.s@school.edu", defaultHash, "Student", isVerified: false, mobileNumber: "0918 345 6789");
                AppUser markApplicant = await EnsureUserAsync(db, "Mark Tan", "mark.t@school.edu", defaultHash, "Student", isVerified: false, mobileNumber: "0919 456 7890");
                AppUser lornaApplicant = await EnsureUserAsync(db, "Lorna Perez", "lorna.p@dormasa.ph", defaultHash, "Landlord", isVerified: false, mobileNumber: "0917 567 8901");
                AppUser kenApplicant = await EnsureUserAsync(db, "Ken Aquino", "ken.a@school.edu", defaultHash, "Student", isVerified: false, mobileNumber: "0920 678 9012");

                db.IdVerifications.AddRange(
                    new IdVerification
                    {
                        UserId = juanApplicant.Id,
                        IdType = "Driver's license",
                        FrontFilePath = "seed/juan-d-front.jpg",
                        BackFilePath = "seed/juan-d-back.jpg",
                        SelfieFilePath = "seed/juan-d-selfie.jpg",
                        Status = "Pending",
                        IsResubmitted = false,
                        SubmittedAt = now.AddHours(-2)
                    },
                    new IdVerification
                    {
                        UserId = carloApplicant.Id,
                        IdType = "Passport",
                        FrontFilePath = "seed/carlo-m-front.jpg",
                        BackFilePath = "seed/carlo-m-back.jpg",
                        SelfieFilePath = "seed/carlo-m-selfie.jpg",
                        Status = "Pending",
                        IsResubmitted = false,
                        SubmittedAt = now.AddHours(-5)
                    },
                    new IdVerification
                    {
                        UserId = beaApplicant.Id,
                        IdType = "PhilSys National ID",
                        FrontFilePath = "seed/bea-s-front.jpg",
                        BackFilePath = "seed/bea-s-back.jpg",
                        SelfieFilePath = "seed/bea-s-selfie.jpg",
                        Status = "Pending",
                        IsResubmitted = true,
                        SubmittedAt = now.AddHours(-26)
                    },
                    new IdVerification
                    {
                        UserId = markApplicant.Id,
                        IdType = "UMID",
                        FrontFilePath = "seed/mark-t-front.jpg",
                        BackFilePath = "seed/mark-t-back.jpg",
                        SelfieFilePath = "seed/mark-t-selfie.jpg",
                        Status = "Pending",
                        IsResubmitted = false,
                        SubmittedAt = now.AddHours(-30)
                    },
                    new IdVerification
                    {
                        UserId = lornaApplicant.Id,
                        IdType = "Driver's license",
                        FrontFilePath = "seed/lorna-p-front.jpg",
                        BackFilePath = "seed/lorna-p-back.jpg",
                        SelfieFilePath = "seed/lorna-p-selfie.jpg",
                        Status = "Pending",
                        IsResubmitted = false,
                        SubmittedAt = now.AddHours(-50)
                    },
                    new IdVerification
                    {
                        UserId = kenApplicant.Id,
                        IdType = "Passport",
                        FrontFilePath = "seed/ken-a-front.jpg",
                        BackFilePath = "seed/ken-a-back.jpg",
                        SelfieFilePath = "seed/ken-a-selfie.jpg",
                        Status = "Pending",
                        IsResubmitted = false,
                        SubmittedAt = now.AddHours(-54)
                    });

                AppUser dinoRejected = await EnsureUserAsync(db, "Dino Ramos", "dino.r@school.edu", defaultHash, "Student", isVerified: false, mobileNumber: "0917 777 1234");
                AppUser ricaRejected = await EnsureUserAsync(db, "Rica Valdez", "rica.v@dormasa.ph", defaultHash, "Landlord", isVerified: false, mobileNumber: "0918 888 2345");

                int existingRejectedCount = await db.IdVerifications.CountAsync(v => v.Status == "Rejected");
                if (existingRejectedCount == 0)
                {
                    db.IdVerifications.AddRange(
                        new IdVerification
                        {
                            UserId = dinoRejected.Id,
                            IdType = "Postal ID",
                            FrontFilePath = "seed/dino-r-front.jpg",
                            BackFilePath = "seed/dino-r-back.jpg",
                            SelfieFilePath = "seed/dino-r-selfie.jpg",
                            Status = "Rejected",
                            SubmittedAt = now.AddHours(-6),
                            ReviewedAt = now,
                            RejectionReason = "ID photo was blurry. Please upload a clearer photo."
                        },
                        new IdVerification
                        {
                            UserId = beaApplicant.Id,
                            IdType = "PhilSys National ID",
                            FrontFilePath = "seed/bea-s-prev-front.jpg",
                            BackFilePath = "seed/bea-s-prev-back.jpg",
                            SelfieFilePath = "seed/bea-s-prev-selfie.jpg",
                            Status = "Rejected",
                            SubmittedAt = now.AddDays(-3),
                            ReviewedAt = now.AddDays(-2),
                            RejectionReason = "Back side of ID was cropped."
                        },
                        new IdVerification
                        {
                            UserId = ricaRejected.Id,
                            IdType = "Driver's license",
                            FrontFilePath = "seed/rica-v-front.jpg",
                            BackFilePath = "seed/rica-v-back.jpg",
                            SelfieFilePath = "seed/rica-v-selfie.jpg",
                            Status = "Rejected",
                            SubmittedAt = now.AddDays(-5),
                            ReviewedAt = now.AddDays(-4),
                            RejectionReason = "Selfie did not clearly show the ID card."
                        });
                }

                var todayApprovedSpecs = new (string Name, string Email, string Role, string IdType)[]
                {
                    ("Sofia Reyes", "sofia.r@school.edu", "Student", "PhilSys National ID"),
                    ("Miguel Cruz", "miguel.c@school.edu", "Student", "Passport"),
                    ("Hannah Lim", "hannah.l@dormasa.ph", "Landlord", "Driver's license"),
                    ("Paolo Garcia", "paolo.g@school.edu", "Student", "UMID")
                };

                foreach (var spec in todayApprovedSpecs)
                {
                    AppUser verifiedUser = await EnsureUserAsync(db, spec.Name, spec.Email, defaultHash, spec.Role, isVerified: true, mobileNumber: "0917 555 0199");
                    db.IdVerifications.Add(new IdVerification
                    {
                        UserId = verifiedUser.Id,
                        IdType = spec.IdType,
                        FrontFilePath = "seed/approved-front.jpg",
                        BackFilePath = "seed/approved-back.jpg",
                        SelfieFilePath = "seed/approved-selfie.jpg",
                        Status = "Approved",
                        SubmittedAt = now.AddHours(-8),
                        ReviewedAt = now
                    });
                }

                await db.SaveChangesAsync();

                int currentApprovedTotal = await db.IdVerifications.CountAsync(v => v.Status == "Approved");
                int remainingHistoricalNeeded = Math.Max(0, 32 - currentApprovedTotal);

                if (remainingHistoricalNeeded > 0)
                {
                    List<AppUser> verifiedPool = await db.Users
                        .Where(u => u.IsIdVerified && u.Role != "Admin")
                        .OrderBy(u => u.Id)
                        .ToListAsync();

                    string[] sampleIdTypes = { "PhilSys National ID", "Driver's license", "Passport", "UMID" };

                    for (int i = 0; i < remainingHistoricalNeeded && verifiedPool.Count > 0; i++)
                    {
                        AppUser targetUser = verifiedPool[i % verifiedPool.Count];
                        db.IdVerifications.Add(new IdVerification
                        {
                            UserId = targetUser.Id,
                            IdType = sampleIdTypes[i % sampleIdTypes.Length],
                            FrontFilePath = $"seed/hist-{i + 1}-front.jpg",
                            BackFilePath = $"seed/hist-{i + 1}-back.jpg",
                            SelfieFilePath = $"seed/hist-{i + 1}-selfie.jpg",
                            Status = "Approved",
                            SubmittedAt = now.AddDays(-(i + 4)),
                            ReviewedAt = now.AddDays(-(i + 3))
                        });
                    }

                    await db.SaveChangesAsync();
                }
            }

            AppUser? carloExisting = await db.Users.FirstOrDefaultAsync(u => u.FullName == "Carlo Mendoza");
            if (carloExisting != null && (carloExisting.MobileNumber != "0917 123 4567" || carloExisting.Email == "carlo.m@dormasa.ph"))
            {
                carloExisting.MobileNumber = "0917 123 4567";
                if (!await db.Users.AnyAsync(u => u.Email == "carlo@email.com" && u.Id != carloExisting.Id))
                {
                    carloExisting.Email = "carlo@email.com";
                }
                await db.SaveChangesAsync();
            }

            List<AppUser> usersMissingMobile = await db.Users
                .Where(u => u.MobileNumber == null || u.MobileNumber == "")
                .ToListAsync();

            if (usersMissingMobile.Count > 0)
            {
                string[] sampleMobiles =
                {
                    "0917 234 5678",
                    "0918 345 6789",
                    "0919 456 7890",
                    "0917 567 8901",
                    "0920 678 9012"
                };

                for (int i = 0; i < usersMissingMobile.Count; i++)
                {
                    usersMissingMobile[i].MobileNumber = sampleMobiles[i % sampleMobiles.Length];
                }

                await db.SaveChangesAsync();
            }

            Accommodation? rizalExisting = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Rizal Bedspace");
            Accommodation? lunaExisting = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Luna Residences");

            if (rizalExisting != null && rizalExisting.DepositTerms != "2 months")
            {
                string hash = authService.HashPassword("Dormasa@123");
                AppUser pia = await EnsureUserAsync(db, "Pia G.", "pia.g@dormasa.ph", hash, "Landlord", isVerified: true, mobileNumber: "0917 610 2233");

                rizalExisting.LandlordId = pia.Id;
                rizalExisting.AvailableSlots = 5;
                rizalExisting.TotalSlots = 10;
                rizalExisting.DepositTerms = "2 months";
                rizalExisting.AdvancePaymentTerms = "1 month";
                rizalExisting.AmenitiesCsv = "Free Wi-Fi,CCTV and guard,Shared kitchen";

                if (lunaExisting != null)
                {
                    lunaExisting.AvailableSlots = 2;
                    lunaExisting.TotalSlots = 6;
                    lunaExisting.DepositTerms = "2 months";
                    lunaExisting.AdvancePaymentTerms = "2 months";
                    lunaExisting.AmenitiesCsv = "Free Wi-Fi,CCTV and guard,Laundry area,Water included,Air conditioning,Parking";
                }

                await db.SaveChangesAsync();
            }

            List<University> allUnis = await db.Universities.ToListAsync();
            bool coordsChanged = false;
            foreach (University uni in allUnis)
            {
                if (uni.ShortName == "PUP Sta. Mesa" && (Math.Abs(uni.Latitude - 14.5979) > 0.0001 || Math.Abs(uni.Longitude - 121.0108) > 0.0001))
                {
                    uni.Latitude = 14.5979;
                    uni.Longitude = 121.0108;
                    coordsChanged = true;
                }
                else if (uni.ShortName == "UST España" && (Math.Abs(uni.Latitude - 14.6098) > 0.0001 || Math.Abs(uni.Longitude - 120.9896) > 0.0001))
                {
                    uni.Latitude = 14.6098;
                    uni.Longitude = 120.9896;
                    coordsChanged = true;
                }
                else if (uni.ShortName == "UP Diliman" && (Math.Abs(uni.Latitude - 14.6537) > 0.0001 || Math.Abs(uni.Longitude - 121.0685) > 0.0001))
                {
                    uni.Latitude = 14.6537;
                    uni.Longitude = 121.0685;
                    coordsChanged = true;
                }
            }

            if (coordsChanged)
            {
                await db.SaveChangesAsync();
            }

            List<int> userIdsWithNotifs = await db.Notifications
                .Select(n => n.UserId)
                .Distinct()
                .ToListAsync();

            var userSetWithNotifs = userIdsWithNotifs.ToHashSet();
            List<AppUser> usersWithoutNotifs = await db.Users
                .Where(u => !userSetWithNotifs.Contains(u.Id))
                .ToListAsync();

            if (usersWithoutNotifs.Count > 0)
            {
                DateTime now = DateTime.UtcNow;
                int sampaguitaId = (await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Sampaguita Dorm"))?.Id ?? 1;
                int lunaId = (await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Luna Residences"))?.Id ?? 5;
                int rizalId = (await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Rizal Bedspace"))?.Id ?? 6;

                foreach (AppUser u in usersWithoutNotifs)
                {
                    if (u.Role == "Admin")
                    {
                        db.Notifications.AddRange(
                            new UserNotification
                            {
                                UserId = u.Id,
                                Category = "Requests",
                                IconType = "verified",
                                TimeGroup = "Today",
                                Title = "Juan D. submitted an ID for verification",
                                Body = "Student · Driver's license waiting in the queue.",
                                TimeLabel = "2 hours ago",
                                ActionLabel = "Review ID",
                                ActionUrl = "/Admin/VerificationQueue",
                                IsRead = false,
                                CreatedAt = now.AddHours(-2)
                            },
                            new UserNotification
                            {
                                UserId = u.Id,
                                Category = "Requests",
                                IconType = "verified",
                                TimeGroup = "Today",
                                Title = "Carlo M. submitted a Passport",
                                Body = "Landlord · Passport waiting in the queue.",
                                TimeLabel = "5 hours ago",
                                ActionLabel = "Review ID",
                                ActionUrl = "/Admin/VerificationQueue",
                                IsRead = false,
                                CreatedAt = now.AddHours(-5)
                            },
                            new UserNotification
                            {
                                UserId = u.Id,
                                Category = "Requests",
                                IconType = "verified",
                                TimeGroup = "This week",
                                Title = "Bea S. resubmitted her PhilSys National ID",
                                Body = "Updated ID photos are ready for verification review.",
                                TimeLabel = "Yesterday",
                                ActionLabel = "Review ID",
                                ActionUrl = "/Admin/VerificationQueue",
                                IsRead = false,
                                CreatedAt = now.AddDays(-1)
                            });
                    }
                    else if (u.Role == "Landlord")
                    {
                        db.Notifications.AddRange(
                            new UserNotification
                            {
                                UserId = u.Id,
                                Category = "Messages",
                                IconType = "message",
                                TimeGroup = "Today",
                                Title = "Bea Cruz sent you a message",
                                Body = "I can also join a waitlist if one is available.",
                                TimeLabel = "9:42 AM",
                                ActionLabel = "Reply",
                                ActionUrl = "/Messages",
                                IsRead = false,
                                CreatedAt = now.AddMinutes(-20)
                            },
                            new UserNotification
                            {
                                UserId = u.Id,
                                Category = "Requests",
                                IconType = "approved",
                                TimeGroup = "Today",
                                Title = "Juan D. requested to rent Sampaguita Dorm",
                                Body = "Verified student · Move-in Jan 2027",
                                TimeLabel = "8:15 AM",
                                ActionLabel = "View request",
                                ActionUrl = "/Landlord/Dashboard",
                                IsRead = false,
                                CreatedAt = now.AddHours(-2)
                            },
                            new UserNotification
                            {
                                UserId = u.Id,
                                Category = "Reviews",
                                IconType = "star",
                                TimeGroup = "This week",
                                Title = "Maria S. left a 5-star review",
                                Body = "Sampaguita Dorm · Quiet at night and the owner fixes problems quickly.",
                                TimeLabel = "Mon",
                                ActionUrl = $"/Listings/Details/{sampaguitaId}#reviewsSection",
                                IsRead = true,
                                CreatedAt = now.AddDays(-2)
                            },
                            new UserNotification
                            {
                                UserId = u.Id,
                                Category = "System",
                                IconType = "verified",
                                TimeGroup = "Earlier",
                                Title = "Your landlord account is verified",
                                Body = "Your Verified landlord badge is active on all published listings.",
                                TimeLabel = "Dec 1",
                                ActionUrl = "/Settings#section-verification",
                                IsRead = true,
                                CreatedAt = now.AddDays(-13)
                            });
                    }
                    else
                    {
                        string firstName = u.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "Juan";

                        db.Notifications.AddRange(
                            new UserNotification
                            {
                                UserId = u.Id,
                                Category = "Messages",
                                IconType = "message",
                                TimeGroup = "Today",
                                Title = "Ana R. sent you a message",
                                Body = "Great, Saturday at 2 PM. Please bring a valid ID.",
                                TimeLabel = "10:24 AM",
                                ActionLabel = "Reply",
                                ActionUrl = "/Messages",
                                IsRead = false,
                                CreatedAt = now.AddMinutes(-15)
                            },
                            new UserNotification
                            {
                                UserId = u.Id,
                                Category = "Requests",
                                IconType = "approved",
                                TimeGroup = "Today",
                                Title = "Your rental request was approved",
                                Body = "Luna Residences · Move-in Jan 2027",
                                TimeLabel = "9:05 AM",
                                ActionLabel = "View details",
                                ActionUrl = $"/Listings/Details/{lunaId}",
                                IsRead = false,
                                CreatedAt = now.AddHours(-1)
                            },
                            new UserNotification
                            {
                                UserId = u.Id,
                                Category = "Reviews",
                                IconType = "star",
                                TimeGroup = "This week",
                                Title = "How was your stay at Rizal Bedspace?",
                                Body = "Your stay has ended. Share your experience with future students.",
                                TimeLabel = "Mon",
                                ActionLabel = "Write a review",
                                ActionUrl = $"/Listings/WriteReview/{rizalId}",
                                IsRead = false,
                                CreatedAt = now.AddDays(-2)
                            },
                            new UserNotification
                            {
                                UserId = u.Id,
                                Category = "Reviews",
                                IconType = "reply",
                                TimeGroup = "This week",
                                Title = "Ana R. replied to your review",
                                Body = $"Thank you, {firstName}. Glad you enjoyed your stay.",
                                TimeLabel = "Sun",
                                ActionUrl = $"/Listings/Details/{sampaguitaId}#reviewsSection",
                                IsRead = true,
                                CreatedAt = now.AddDays(-3)
                            },
                            new UserNotification
                            {
                                UserId = u.Id,
                                Category = "System",
                                IconType = "heart",
                                TimeGroup = "Earlier",
                                Title = "Luna Residences has 2 slots left",
                                Body = "A place you saved is almost full.",
                                TimeLabel = "Dec 6",
                                ActionUrl = $"/Listings/Details/{lunaId}",
                                IsRead = true,
                                CreatedAt = now.AddDays(-8)
                            },
                            new UserNotification
                            {
                                UserId = u.Id,
                                Category = "System",
                                IconType = "verified",
                                TimeGroup = "Earlier",
                                Title = "Your account is verified",
                                Body = "You can now rent, message and review.",
                                TimeLabel = "Dec 3",
                                ActionUrl = "/Settings#section-verification",
                                IsRead = true,
                                CreatedAt = now.AddDays(-11)
                            });
                    }
                }

                await db.SaveChangesAsync();
            }

            // Seed 4 saved places (3 Available + 1 Full) for Student accounts that have 0 saved listings
            Accommodation? savedSampaguita = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Sampaguita Dorm");
            Accommodation? savedLuna = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Luna Residences");
            Accommodation? savedKalayaan = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Kalayaan Dorm");
            Accommodation? savedAnnexFull = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Sampaguita Annex");

            if (savedSampaguita != null && savedLuna != null && savedKalayaan != null && savedAnnexFull != null)
            {
                List<int> usersWithSaved = await db.SavedListings
                    .Select(s => s.UserId)
                    .Distinct()
                    .ToListAsync();

                var savedSet = usersWithSaved.ToHashSet();
                List<AppUser> studentsWithoutSaved = await db.Users
                    .Where(u => u.Role == "Student" && !savedSet.Contains(u.Id))
                    .ToListAsync();

                if (studentsWithoutSaved.Count > 0)
                {
                    foreach (AppUser stu in studentsWithoutSaved)
                    {
                        db.SavedListings.AddRange(
                            new SavedListing
                            {
                                UserId = stu.Id,
                                AccommodationId = savedSampaguita.Id,
                                SavedAt = new DateTime(2026, 12, 6, 4, 0, 0, DateTimeKind.Utc)
                            },
                            new SavedListing
                            {
                                UserId = stu.Id,
                                AccommodationId = savedLuna.Id,
                                SavedAt = new DateTime(2026, 12, 6, 3, 0, 0, DateTimeKind.Utc)
                            },
                            new SavedListing
                            {
                                UserId = stu.Id,
                                AccommodationId = savedKalayaan.Id,
                                SavedAt = new DateTime(2026, 11, 28, 4, 0, 0, DateTimeKind.Utc)
                            },
                            new SavedListing
                            {
                                UserId = stu.Id,
                                AccommodationId = savedAnnexFull.Id,
                                SavedAt = new DateTime(2026, 11, 20, 4, 0, 0, DateTimeKind.Utc)
                            });
                    }

                    await db.SaveChangesAsync();
                }
            }
        }

        private static async Task<AppUser> EnsureUserAsync(
            ApplicationDbContext db,
            string fullName,
            string email,
            string passwordHash,
            string role,
            bool isVerified = true,
            string? mobileNumber = null)
        {
            AppUser? existing = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (existing != null)
            {
                return existing;
            }

            var user = new AppUser
            {
                FullName = fullName,
                Email = email,
                MobileNumber = mobileNumber,
                PasswordHash = passwordHash,
                Role = role,
                IsIdVerified = isVerified,
                AccountStatus = "Active"
            };

            db.Users.Add(user);
            await db.SaveChangesAsync();
            return user;
        }
    }
}