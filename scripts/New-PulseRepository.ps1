# Run inside the reviewed Git checkout. Only a NEW public Me3lony/PULSE is allowed.
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
$repo='Me3lony/PULSE'
$meta=Get-Content -Raw scripts/repository.json | ConvertFrom-Json
$login=gh api user --jq .login
if ($LASTEXITCODE -ne 0 -or $login -ne 'Me3lony') { throw 'GitHub account mismatch.' }
$head=git rev-parse refs/heads/main
if ($LASTEXITCODE -ne 0 -or !$head) { throw 'Missing main branch.' }
$tag=git rev-parse 'refs/tags/v0.1.0-alpha^{commit}'
if ($LASTEXITCODE -ne 0 -or $tag -ne $head) { throw 'Expected the reviewed alpha tag at main.' }
gh repo create $repo --public --description $meta.description
if ($LASTEXITCODE -ne 0) { throw 'Creation failed. Inspect any existing repository before proceeding.' }
$topicArgs=foreach ($topic in $meta.topics) { '--add-topic'; $topic }
gh repo edit $repo @topicArgs
if ($LASTEXITCODE -ne 0) { throw 'Topic update failed.' }
git push --atomic "https://github.com/$repo.git" refs/heads/main refs/tags/v0.1.0-alpha
if ($LASTEXITCODE -ne 0) { throw 'Push failed.' }
