#!/bin/bash
# Git operations for Picker

# Add remote for external repository
add_remote() {
    local remote_name=$1
    local repo_url=$2
    
    if [ -z "$remote_name" ] || [ -z "$repo_url" ]; then
        log_error "Missing required parameters for add_remote"
        return 1
    fi
    
    if git remote | grep -q "^${remote_name}$"; then
        log_info "Remote '$remote_name' already exists, updating..."
        git remote set-url "$remote_name" "$repo_url" || {
            log_error "Failed to update remote '$remote_name'"
            return 1
        }
    else
        log_info "Adding remote '$remote_name': $repo_url"
        git remote add "$remote_name" "$repo_url" || {
            log_error "Failed to add remote '$remote_name'"
            return 1
        }
    fi
    
    log_info "Fetching from $remote_name..."
    git fetch "$remote_name" --quiet || {
        log_error "Failed to fetch from '$remote_name'"
        return 1
    }
    
    return 0
}

# Parse upstream format and return remote name, branch, and URL
parse_upstream() {
    local upstream=$1
    
    if [ -z "$upstream" ]; then
        log_error "Missing upstream parameter"
        return 1
    fi
    
    local remote_name
    local remote_branch
    local repo_url=""
    
    if [[ "$upstream" == *"/"*":"* ]]; then
        # Format: owner/repo:branch (external repo)
        local owner_repo=$(echo "$upstream" | cut -d':' -f1)
        remote_branch=$(echo "$upstream" | cut -d':' -f2)
        remote_name="upstream_${owner_repo//\//_}"
        repo_url="https://github.com/${owner_repo}.git"
    else
        # Format: owner:branch or just branch (same repo)
        if [[ "$upstream" == *":"* ]]; then
            remote_branch=$(echo "$upstream" | cut -d':' -f2)
            remote_name="origin"
        else
            remote_branch="$upstream"
            remote_name="origin"
        fi
    fi
    
    echo "${remote_name}|${remote_branch}|${repo_url}"
}

# Setup branch for cherry-picking
setup_branch() {
    local base_branch=$1
    
    if [ -z "$base_branch" ]; then
        log_error "Missing base branch parameter"
        return 1
    fi
    
    log_info "Checking out $base_branch"
    git checkout "$base_branch" --quiet || {
        log_error "Failed to checkout '$base_branch'"
        return 1
    }
    
    git pull origin "$base_branch" --quiet || {
        log_warn "Failed to pull latest changes for '$base_branch' - continuing anyway"
    }
    
    return 0
}

# Get list of commits to cherry-pick
get_commits_to_pick() {
    local base_branch=$1
    local upstream_ref=$2
    
    # Log to stderr to avoid polluting the return value
    log_info "Comparing $base_branch with $upstream_ref" >&2
    
    # Check if there are new commits
    local new_commits=$(git log --oneline "$base_branch..$upstream_ref" --no-merges)
    
    if [ -z "$new_commits" ]; then
        return 1  # No commits
    fi
    
    local commit_count=$(echo "$new_commits" | wc -l)
    # Log to stderr to avoid polluting the return value
    log_info "Found $commit_count new commit(s) to cherry-pick" >&2
    
    # Get commit SHAs in reverse order (oldest first)
    # Output ONLY the commit SHAs to stdout
    git rev-list --reverse "$base_branch..$upstream_ref" --no-merges
    
    return 0
}

# Push cherry-picked commits
push_commits() {
    local base_branch=$1
    local count=$2
    
    if [ -z "$base_branch" ]; then
        log_error "Missing base branch parameter"
        return 1
    fi
    
    if [ $count -gt 0 ]; then
        log_info "Pushing $count cherry-picked commit(s) to $base_branch"
        git push origin "$base_branch" || {
            log_error "Failed to push commits to '$base_branch'"
            return 1
        }
        log_info "✓ Successfully pushed all successful commits"
        return 0
    else
        log_warn "No commits were successfully cherry-picked"
        return 1
    fi
}
