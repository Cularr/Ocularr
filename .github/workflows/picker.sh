#!/bin/bash
set -e

# Picker: Automated Cherry-Pick Bot
# Main entry point that orchestrates all modules

# Get the directory where this script is located
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
LIB_DIR="${SCRIPT_DIR}/lib"

# Source all library modules
source "${LIB_DIR}/logging.sh"
source "${LIB_DIR}/config.sh"
source "${LIB_DIR}/commit-checks.sh"
source "${LIB_DIR}/git-ops.sh"
source "${LIB_DIR}/issue-ops.sh"
source "${LIB_DIR}/cherry-pick.sh"

# Main function
main() {
    log_info "=== Picker: Automated Cherry-Pick Bot ==="
    
    # Check if gh CLI is installed
    if ! command -v gh &> /dev/null; then
        log_error "GitHub CLI (gh) is not installed. Please install it first."
        exit 1
    fi
    
    # Check if git is configured
    if [ -z "$(git config user.name)" ] || [ -z "$(git config user.email)" ]; then
        log_error "Git user.name and user.email must be configured"
        exit 1
    fi
    
    # Parse and validate config
    parse_config
    
    # Configure git
    git config --global --add safe.directory "$PWD" 2>/dev/null || true
    
    # Process all rules
    process_rules
    
    log_info "=== Picker finished ==="
}

# Run main
main "$@"
