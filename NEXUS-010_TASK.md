name: Run Gemini Coding Task

on:
  workflow_dispatch:
    inputs:
      task_file:
        description: "مسیر فایل تسک (مثلاً NEXUS-009_TASK.md)"
        required: true
        default: "GEMINI_UNITY_TASK.md"
      target_dir:
        description: "پوشه کدهایی که Gemini اجازه تغییر آن را دارد"
        required: true
        default: "UnityProject/Assets/_NEXUS"
      model:
        description: "مدل Gemini"
        required: false
        default: "gemini-2.5-flash"

permissions:
  contents: write
  pull-requests: write

jobs:
  run-gemini:
    runs-on: ubuntu-latest
    steps:
      - name: Checkout repository
        uses: actions/checkout@v4
        with:
          fetch-depth: 0

      - name: Setup Python
        uses: actions/setup-python@v5
        with:
          python-version: "3.11"

      - name: Run Gemini Task
        env:
          GEMINI_API_KEY: ${{ secrets.GEMINI_API_KEY }}
          TASK_FILE: ${{ inputs.task_file }}
          TARGET_DIR: ${{ inputs.target_dir }}
          GEMINI_MODEL: ${{ inputs.model }}
          RUN_NUMBER: ${{ github.run_number }}
        run: python3 .github/scripts/run_gemini.py

      - name: Commit, Push & Open PR
        env:
          GH_TOKEN: ${{ github.token }}
          RUN_NUMBER: ${{ github.run_number }}
          TASK_FILE: ${{ inputs.task_file }}
        run: |
          if [ -z "$(git status --porcelain)" ]; then
            echo "No code changes produced by Gemini."
            exit 0
          fi
          BRANCH="gemini-task-${RUN_NUMBER}"
          git config user.name "github-actions[bot]"
          git config user.email "github-actions[bot]@users.noreply.github.com"
          git checkout -b "$BRANCH"
          git add -A
          git commit -m "NEXUS: automated Gemini changes for ${TASK_FILE}"
          git push -u origin "$BRANCH"
          gh pr create \
            --title "Gemini Task #${RUN_NUMBER}: ${TASK_FILE}" \
            --body-file .gemini_report.md \
            --base "${{ github.ref_name }}" \
            --head "$BRANCH"
            
