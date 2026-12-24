import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/scheduleRuleControllerGetTransport.metadata.generated.json";
import type { ScheduleRuleDto } from "../schedulerules/types/ScheduleRuleDto.generated";
export const scheduleRuleControllerGetTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const scheduleRuleControllerGetTransport = defineEndpointTransport<{ id: string; }, ScheduleRuleDto>(scheduleRuleControllerGetTransportMetadata);
