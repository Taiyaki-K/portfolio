@echo off
setlocal

rem Usage: git-sync-main.bat [repo_path] [base_branch]
rem   Updates local <base_branch> (default: main) from origin, then merges it
rem   into the currently checked-out branch. The current branch stays checked out.
rem   SourceTree custom action: pass $REPO as the first parameter.

if not "%~1"=="" cd /d "%~1" || exit /b 1
set "BASE=%~2"
if "%BASE%"=="" set "BASE=main"

set "CUR="
for /f "delims=" %%b in ('git rev-parse --abbrev-ref HEAD') do set "CUR=%%b"
if not defined CUR (
  echo ERROR: not a git repository, or no commits yet.
  goto :fail
)
if "%CUR%"=="HEAD" (
  echo ERROR: detached HEAD. Check out a branch first.
  goto :fail
)

if /i "%CUR%"=="%BASE%" (
  echo Current branch is %BASE%. Pulling only...
  git pull --ff-only origin %BASE% || goto :fail
  goto :done
)

echo [1/2] Updating local %BASE% from origin/%BASE% ...
git fetch origin %BASE%:%BASE% || goto :fail

echo [2/2] Merging %BASE% into %CUR% ...
git merge --autostash %BASE% || goto :fail

rem Restoring the autostash can leave conflicts even though the merge itself succeeded.
git diff --name-only --diff-filter=U | findstr "." >nul
if not errorlevel 1 (
  echo.
  echo WARNING: conflicts while restoring your uncommitted changes.
  echo They are kept in "git stash list". Resolve the conflicts, then run "git stash drop".
  exit /b 1
)

:done
echo.
echo Done. On branch %CUR%.
exit /b 0

:fail
echo.
echo FAILED. Resolve the problem above (e.g. merge conflicts) and retry.
exit /b 1
