import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingWorkflowControllerGetScheduleTransport.metadata.generated.json";
import type { ScheduleView } from "../booking-workflow/types/ScheduleView.generated";
export const bookingWorkflowControllerGetScheduleTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingWorkflowControllerGetScheduleTransport = defineEndpointTransport<void, ScheduleView>(bookingWorkflowControllerGetScheduleTransportMetadata);
