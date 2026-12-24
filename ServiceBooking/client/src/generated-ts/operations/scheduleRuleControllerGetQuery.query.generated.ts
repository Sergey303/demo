import { defineQueryBinding } from "../runtime/queryRuntime";
import { scheduleRuleControllerGetTransportMetadata } from "./scheduleRuleControllerGetTransport.transport.generated";
import type { ScheduleRuleDto } from "../schedulerules/types/ScheduleRuleDto.generated";
export const scheduleRuleControllerGetQuery = defineQueryBinding<{ id: string; }, ScheduleRuleDto>({
  endpointKey: "get:/api/schedulerules/{id}",
  transportMetadata: scheduleRuleControllerGetTransportMetadata,
  realtimeLinks: [],
  availability: {"featureKeys": [], "policyKeys": ["ScheduleRule.Read"], "capabilityKeys": [], "providerKeys": [], "environmentScopes": [], "disabledReasonKey": null},
  errorRefs: ["schedule.rule.not_found"],
});
