import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingWorkflowControllerCalendarTransport.metadata.generated.json";
import type { CalendarView } from "../booking-workflow/types/CalendarView.generated";
export const bookingWorkflowControllerCalendarTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingWorkflowControllerCalendarTransport = defineEndpointTransport<{ slug: string; }, CalendarView>(bookingWorkflowControllerCalendarTransportMetadata);
