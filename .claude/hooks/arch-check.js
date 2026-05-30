// arch-check.js — Match3LogueLike 아키텍처 위반 감지 훅
// PreToolUse(Write|Edit) 시 실행. permissionDecision:deny = 차단, exit(0) = 통과

process.stdin.resume();
let data = '';
process.stdin.on('data', chunk => data += chunk);
process.stdin.on('end', () => {
  try {
    const input = JSON.parse(data);
    const filePath = (input.tool_input?.file_path || '').replace(/\\/g, '/');
    const content = input.tool_input?.new_string || input.tool_input?.content || '';

    if (!content) process.exit(0);
    if (!filePath.endsWith('.cs')) process.exit(0);

    const warnings = [];

    // 1. Scripts/Data에 MonoBehaviour 상속 금지
    if (filePath.includes('Scripts/Data') && /:\s*MonoBehaviour\b/.test(content)) {
      warnings.push('🚨 [arch] Scripts/Data에 MonoBehaviour 상속 금지 → SO/interface/enum만 허용');
    }

    // 2. Find() / FindObjectOfType() 런타임 호출 금지
    if (/\bFind(?:ObjectOfType)?\s*[<(]/.test(content)) {
      warnings.push('🚨 [arch] Find()/FindObjectOfType() 런타임 호출 금지 → 인젝션 또는 SO 참조로 교체');
    }

    // 3. Update() 내 LINQ 금지 (단일/멀티라인 모두 처리)
    const updateIdx = content.search(/void\s+Update\s*\(\s*\)/);
    if (updateIdx !== -1) {
      const afterUpdate = content.slice(updateIdx);
      const braceStart = afterUpdate.indexOf('{');
      if (braceStart !== -1) {
        let depth = 0, bodyEnd = braceStart;
        for (let i = braceStart; i < afterUpdate.length; i++) {
          if (afterUpdate[i] === '{') depth++;
          else if (afterUpdate[i] === '}') { depth--; if (depth === 0) { bodyEnd = i; break; } }
        }
        const updateBody = afterUpdate.slice(braceStart, bodyEnd + 1);
        if (/\.(Where|Select|FirstOrDefault|Any|OrderBy|GroupBy)\s*\(/.test(updateBody)) {
          warnings.push('⚠️  [perf] Update()에 LINQ 사용 감지 → 캐싱 또는 로직 이동 필요');
        }
      }
    }

    // 4. Scripts/UI 내 문자열 리터럴 금지 (LocalizationManager 미사용)
    if (filePath.includes('Scripts/UI') && !/LocalizationManager/.test(content)) {
      const literals = content.match(/=\s*"[\uAC00-\uD7A3a-zA-Z][^"]{1,}"/g);
      if (literals && literals.length > 0) {
        warnings.push(`⚠️  [i18n] UI 파일에 문자열 리터럴 감지 → LocalizationManager.Get(key) 사용`);
      }
    }

    // 5. Board ↔ Combat 직접 참조 금지
    if (filePath.includes('Scripts/Board') && /using\s+Match3\.Combat\b/.test(content)) {
      warnings.push('🚨 [arch] Board에서 Combat 직접 참조 금지 → EventBus 사용');
    }
    if (filePath.includes('Scripts/Combat') && /using\s+Match3\.Board\b/.test(content)) {
      warnings.push('🚨 [arch] Combat에서 Board 직접 참조 금지 → EventBus 사용');
    }

    if (warnings.length > 0) {
      process.stderr.write(warnings.join('\n') + '\n');
      process.exit(2);
    }

    process.exit(0);
  } catch (e) {
    // 파싱 실패 시 통과 (hook 오류가 작업을 막으면 안 됨)
    process.exit(0);
  }
});
