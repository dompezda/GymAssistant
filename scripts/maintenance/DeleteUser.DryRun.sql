
SET XACT_ABORT ON;

DECLARE @UserId uniqueidentifier = NULL;

IF @UserId IS NULL
    THROW 50000, 'Podaj identyfikator uzytkownika.', 1;
IF ISNULL(CONVERT(int, SERVERPROPERTY('IsLocalDB')), 0) <> 1
   OR DB_NAME() <> 'GymAssistantDb'
    THROW 50001, 'Nieprawidlowe srodowisko testowe.', 1;

IF @@TRANCOUNT <> 0
    THROW 50002, 'Istnieje otwarta transakcja.', 1;

IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE Id = @UserId)
    THROW 50003, 'Uzytkownik nie istnieje.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Zapamietanie rekordow przed usunieciem

    SELECT e.Id, s.UserId
    INTO #SessionExercises
    FROM dbo.WorkoutSessionExercises e
    JOIN dbo.WorkoutSessions s
        ON s.Id = e.WorkoutSessionId;

    SELECT s.Id, e.UserId
    INTO #SessionSets
    FROM dbo.WorkoutSessionSets s
    JOIN #SessionExercises e
        ON e.Id = s.WorkoutSessionExerciseId;

    SELECT e.Id, t.UserId
    INTO #TemplateExercises
    FROM dbo.WorkoutTemplateExercises e
    JOIN dbo.WorkoutTemplates t
        ON t.Id = e.WorkoutTemplateId;

    SELECT mg.Id, e.OwnerUserId AS UserId
    INTO #MuscleGroups
    FROM dbo.ExerciseMuscleGroups mg
    JOIN dbo.Exercises e
        ON e.Id = mg.ExerciseId;

    -- Usuwanie danych uzytkownika

    DELETE FROM dbo.WorkoutSessions
    WHERE UserId = @UserId;

    DELETE FROM dbo.WorkoutTemplates
    WHERE UserId = @UserId;

    DELETE FROM dbo.Exercises
    WHERE OwnerUserId = @UserId
      AND IsSystem = 0;

    DELETE FROM dbo.AspNetUsers
    WHERE Id = @UserId;

    -- Weryfikacja podstawowych rekordow

    SELECT
        (SELECT COUNT(*) FROM dbo.AspNetUsers
            WHERE Id = @UserId) AS Users,
        (SELECT COUNT(*) FROM dbo.WorkoutSessions
            WHERE UserId = @UserId) AS Sessions,
        (SELECT COUNT(*) FROM dbo.WorkoutTemplates
            WHERE UserId = @UserId) AS Templates,
        (SELECT COUNT(*) FROM dbo.Exercises
            WHERE OwnerUserId = @UserId) AS CustomExercises,
        (SELECT COUNT(*) FROM dbo.RefreshTokens
            WHERE UserId = @UserId) AS RefreshTokens;

    -- Weryfikacja rekordow podlegajacych CASCADE

    SELECT 'SessionExercises' AS TableName,
        COUNT(CASE WHEN b.UserId = @UserId
            AND a.Id IS NULL THEN 1 END) AS DeletedOwn,
        COUNT(CASE WHEN b.UserId <> @UserId
            AND a.Id IS NULL THEN 1 END) AS DeletedOther
    FROM #SessionExercises b
    LEFT JOIN dbo.WorkoutSessionExercises a ON a.Id = b.Id

    UNION ALL

    SELECT 'SessionSets',
        COUNT(CASE WHEN b.UserId = @UserId
            AND a.Id IS NULL THEN 1 END),
        COUNT(CASE WHEN b.UserId <> @UserId
            AND a.Id IS NULL THEN 1 END)
    FROM #SessionSets b
    LEFT JOIN dbo.WorkoutSessionSets a ON a.Id = b.Id

    UNION ALL

    SELECT 'TemplateExercises',
        COUNT(CASE WHEN b.UserId = @UserId
            AND a.Id IS NULL THEN 1 END),
        COUNT(CASE WHEN b.UserId <> @UserId
            AND a.Id IS NULL THEN 1 END)
    FROM #TemplateExercises b
    LEFT JOIN dbo.WorkoutTemplateExercises a ON a.Id = b.Id

    UNION ALL

    SELECT 'MuscleGroups',
        COUNT(CASE WHEN b.UserId = @UserId
            AND a.Id IS NULL THEN 1 END),
        COUNT(CASE WHEN (b.UserId <> @UserId
            OR b.UserId IS NULL)
            AND a.Id IS NULL THEN 1 END)
    FROM #MuscleGroups b
    LEFT JOIN dbo.ExerciseMuscleGroups a ON a.Id = b.Id;

    ROLLBACK TRANSACTION;

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;

SELECT @@TRANCOUNT AS OpenTransactions;